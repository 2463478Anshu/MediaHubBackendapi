using DigContMngtAndSubsPtfrmApi.Dtos.Library;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    /// <summary>
    /// Service to fetch a unified library view of admin-owned media (Videos, Articles, Podcasts).
    /// </summary>
    public sealed class AdminMediaLibraryService : IAdminMediaLibraryService
    {
        private readonly AppDbContext _db;

        public AdminMediaLibraryService(AppDbContext db) => _db = db;

        /// <summary>
        /// Core, server-translatable shape used BEFORE any Concat/Union.
        /// No client-only methods here.
        /// </summary>
        private sealed class RowCore
        {
            public Guid Id { get; init; }
            public string Type { get; init; } = default!;
            public string Title { get; init; } = default!;
            public string Category { get; init; } = "Uncategorized";
            public bool Premium { get; init; }
            public DateTime CreatedAt { get; init; }
            public string? FileName { get; init; }
            public string? RawContent { get; init; } // Article.Content or Podcast.Description (optional)
        }

        public async Task<PagedAdminLibraryDto> GetLibraryAsync(
            Guid adminUserId,
            AdminLibraryFilter filter,
            CancellationToken ct = default)
        {
            // Normalize filter
            var type = (filter.Type ?? "All").Trim();
            var q = (filter.Q ?? string.Empty).Trim();
            var category = (filter.Category ?? string.Empty).Trim();
            var limit = Math.Clamp(filter.Limit <= 0 ? 50 : filter.Limit, 1, 100);

            // Base queries (owner-scoped)
            var videoQ = _db.Videos.AsNoTracking()
                .Where(v => v.CreatedByUserId == adminUserId);

            var articleQ = _db.Articles.AsNoTracking()
                .Where(a => a.CreatedByUserId == adminUserId);

            var podcastQ = _db.Podcasts.AsNoTracking()
                .Where(p => p.CreatedByUserId == adminUserId);

            // Project to a minimal, translatable core shape (NO client-side computations)
            IQueryable<RowCore> videoCore = videoQ.Select(v => new RowCore
            {
                Id = v.Id,
                Type = "Video",
                Title = v.Title,
                Category = v.Category ?? "Uncategorized",
                Premium = v.Premium,
                CreatedAt = v.CreatedAt,
                FileName = v.FileName,     // string?
                RawContent = null           // not applicable
            });

            IQueryable<RowCore> articleCore = articleQ.Select(a => new RowCore
            {
                Id = a.Id,
                Type = "Article",
                Title = a.Title,
                Category = a.Category ?? "Uncategorized",
                Premium = a.Premium,
                CreatedAt = a.CreatedAt,
                FileName = a.FileName,     // string?
                RawContent = a.Content      // may be null
            });

            IQueryable<RowCore> podcastCore = podcastQ.Select(p => new RowCore
            {
                Id = p.Id,
                Type = "Podcast",
                Title = p.Title,
                Category = p.Category ?? "Uncategorized",
                Premium = p.Premium,
                CreatedAt = p.CreatedAt,
                FileName = p.FileName,     // string?
                RawContent = p.Description  // optional preview source
            });

            // Type filter -> choose one branch or unify all BEFORE any client projection
            IQueryable<RowCore> unified = type.ToLowerInvariant() switch
            {
                "video" => videoCore,
                "article" => articleCore,
                "podcast" => podcastCore,
                _ => videoCore.Concat(articleCore).Concat(podcastCore)
            };

            // Category filter (case-insensitive) – translatable
            if (!string.IsNullOrWhiteSpace(category))
            {
                var catLower = category.ToLowerInvariant();
                unified = unified.Where(x => x.Category.ToLower() == catLower);
            }

            // Search filter (case-insensitive).
            // Also support exact Guid match if q parses as Guid (translatable).
            if (!string.IsNullOrWhiteSpace(q))
            {
                var qLower = q.ToLowerInvariant();
                var guidMatch = Guid.TryParse(q, out var gid);

                unified = unified.Where(x =>
                    (guidMatch && x.Id == gid) ||
                    x.Title.ToLower().Contains(qLower) ||
                    x.Category.ToLower().Contains(qLower) ||
                    (x.FileName != null && x.FileName.ToLower().Contains(qLower)) ||
                    (x.RawContent != null && x.RawContent.ToLower().Contains(qLower))
                );
            }

            // (v1) No cursor filter here to keep it fully translatable and stable.
            // Order & materialize
            var pageRows = await unified
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Take(limit)
                .ToListAsync(ct);

            // Final projection to DTO happens AFTER materialization (safe for any client-only ops)
            var items = pageRows.Select(x => new AdminLibraryItemDto
            {
                Id = x.Id,
                Type = x.Type,
                Title = x.Title,
                Category = x.Category ?? "Uncategorized",
                Premium = x.Premium,
                CreatedAt = EnsureUtc(x.CreatedAt),
                FileName = x.FileName,
                ContentSnippet = x.Type == "Article"
                    ? MakeSnippet(x.RawContent, 120)   // only show for Article
                    : null,
                ViewPath = x.Type switch
                {
                    "Video" => "/videos/" + x.Id.ToString(),
                    "Article" => "/articles/" + x.Id.ToString(),
                    "Podcast" => "/podcast/" + x.Id.ToString(),
                    _ => "/" + x.Id.ToString()
                }
            }).ToList();

            // We are not returning a cursor in v1
            return new PagedAdminLibraryDto
            {
                Items = items,
                NextCursor = null
            };
        }

        private static DateTime EnsureUtc(DateTime dt)
        {
            return dt.Kind switch
            {
                DateTimeKind.Utc => dt,
                DateTimeKind.Local => dt.ToUniversalTime(),
                _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
            };
        }

        private static string? MakeSnippet(string? content, int max)
        {
            if (string.IsNullOrWhiteSpace(content)) return null;
            var trimmed = content.Trim();
            if (trimmed.Length <= max) return trimmed;
            return trimmed.Substring(0, max);
        }

        // Keep these helpers if you later add keyset cursoring
        private static string EncodeCursor(DateTime createdAtUtc, Guid id)
        {
            var payload = $"{createdAtUtc.Ticks}:{id}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
        }

        private static (DateTime? createdAtUtc, Guid? id) TryDecodeCursor(string? after)
        {
            if (string.IsNullOrWhiteSpace(after))
                return (null, null);

            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(after));
                var parts = decoded.Split(':', 2);
                if (parts.Length != 2) return (null, null);

                if (!long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks))
                    return (null, null);

                if (!Guid.TryParse(parts[1], out var id))
                    return (null, null);

                var dt = new DateTime(ticks, DateTimeKind.Utc);
                return (dt, id);
            }
            catch
            {
                return (null, null);
            }
        }
    }
}