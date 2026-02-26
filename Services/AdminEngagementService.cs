using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public class AdminEngagementService : IAdminEngagementService
    {
        private readonly AppDbContext _db;

        public AdminEngagementService(AppDbContext db) => _db = db;

        public async Task<AdminEngagementSummaryDto> GetAdminSummaryAsync(Guid adminUserId, string? type = "All")
        {
            // 1) Build content query per type using your actual Id properties
            var videoQ = _db.Videos.Where(v => v.CreatedByUserId == adminUserId)
                .Select(v => new { Id = v.Id, Type = "Video", v.Title, Category = (string?)(v.Category ?? "Uncategorized"), v.CreatedAt });

            var articleQ = _db.Articles.Where(a => a.CreatedByUserId == adminUserId)
                .Select(a => new { Id = a.Id, Type = "Article", a.Title, Category = (string?)(a.Category ?? "Uncategorized"), a.CreatedAt });

            var podcastQ = _db.Podcasts.Where(p => p.CreatedByUserId == adminUserId)
                .Select(p => new { Id = p.Id, Type = "Podcast", p.Title, Category = (string?)(p.Category ?? "Uncategorized"), p.CreatedAt });

            var typeLower = (type ?? "All").ToLowerInvariant();
            var union = typeLower switch
            {
                "video" => videoQ,
                "article" => articleQ,
                "podcast" => podcastQ,
                _ => videoQ.Concat(articleQ).Concat(podcastQ)
            };

            // 2) Join content rows with content counters
            var rows = await union
                .GroupJoin(
                    _db.ContentEngagementCounters,
                    c => new { ContentType = c.Type, ContentId = c.Id },
                    cnt => new { ContentType = cnt.ContentType.ToString(), ContentId = cnt.ContentId },
                    (c, counters) => new { c, counters }
                )
                .SelectMany(x => x.counters.DefaultIfEmpty(),
                    (x, cnt) => new
                    {
                        x.c.Id,
                        x.c.Type,
                        x.c.Title,
                        Category = x.c.Category ?? "Uncategorized",
                        x.c.CreatedAt,
                        Views = cnt != null ? cnt.ViewsCount : 0,
                        Likes = cnt != null ? cnt.LikesCount : 0,
                        Comments = cnt != null ? cnt.CommentsCount : 0,
                        // Raw per-content subs (often 0 if you don't maintain them)
                        SubsPerContent = cnt != null ? cnt.SubscribersCount : 0
                    })
                .ToListAsync();

            // 3) Get CREATOR-LEVEL subscribers once (preferred)
            long creatorSubscribers =
                await _db.CreatorEngagementCounters
                    .Where(c => c.CreatorUserId == adminUserId)
                    .Select(c => (long?)c.SubscribersCount)
                    .FirstOrDefaultAsync()
                ?? await _db.CreatorFollows.LongCountAsync(cf => cf.CreatorUserId == adminUserId);

            // 4) Project to DTO rows; if per-content subs is zero, fallback to creator-level (so UI bars aren't empty)
            var dtoRows = rows.Select(r => new AdminEngagementRowDto
            {
                Id = r.Id,
                Type = r.Type,
                Title = r.Title,
                Category = r.Category,
                CreatedAt = r.CreatedAt,
                Views = r.Views,
                Likes = r.Likes,
                Comments = r.Comments,
                Subscriptions = r.SubsPerContent > 0 ? r.SubsPerContent : creatorSubscribers
            }).ToList();

            // 5) Totals: views/likes/comments sum; subscriptions use CREATOR total (not sum of rows)
            var totals = new
            {
                views = dtoRows.Sum(r => r.Views),
                likes = dtoRows.Sum(r => r.Likes),
                comments = dtoRows.Sum(r => r.Comments),
                subs = creatorSubscribers
            };

            var top = dtoRows
                .OrderByDescending(r => r.Likes)
                .ThenByDescending(r => r.Comments)
                .Take(5)
                .ToList();

            return new AdminEngagementSummaryDto
            {
                Items = dtoRows,
                TotalViews = totals.views,
                TotalLikes = totals.likes,
                TotalComments = totals.comments,
                TotalSubscriptions = totals.subs,
                TopContent = top
            };
        }

        public async Task<PagedAdminCommentsDto> GetAdminCommentsAsync(Guid adminUserId, int limit = 50, string? after = null)
        {
            limit = Math.Clamp(limit, 1, 100);

            // Cursor uses CommentId (Guid as string)
            Guid? afterId = null;
            if (!string.IsNullOrWhiteSpace(after) && Guid.TryParse(after, out var tmp))
                afterId = tmp;

            // Collect content IDs owned by the admin
            var videoIds = await _db.Videos
                .Where(v => v.CreatedByUserId == adminUserId)
                .Select(v => v.Id)
                .ToListAsync();

            var articleIds = await _db.Articles
                .Where(a => a.CreatedByUserId == adminUserId)
                .Select(a => a.Id)
                .ToListAsync();

            var podcastIds = await _db.Podcasts
                .Where(p => p.CreatedByUserId == adminUserId)
                .Select(p => p.Id)
                .ToListAsync();

            // Comments for owned content (union per kind)
            var qVideo = _db.Comments
                .Where(c => c.ContentType == ContentKind.Video && videoIds.Contains(c.ContentId));

            var qArticle = _db.Comments
                .Where(c => c.ContentType == ContentKind.Article && articleIds.Contains(c.ContentId));

            var qPodcast = _db.Comments
                .Where(c => c.ContentType == ContentKind.Podcast && podcastIds.Contains(c.ContentId));

            var commentsQ = qVideo.Concat(qArticle).Concat(qPodcast);

            if (afterId.HasValue)
                commentsQ = commentsQ.Where(c => string.CompareOrdinal(c.CommentId.ToString(), afterId.Value.ToString()) > 0);

            var pageItems = await commentsQ
                .OrderBy(c => c.CommentId) // stable cursor
                .Take(limit)
                .Select(c => new
                {
                    c.CommentId,
                    c.ContentId,
                    c.ContentType,
                    c.Body,
                    c.IsReviewed,
                    c.CreatedAt,
                    c.UserId
                })
                .ToListAsync();

            // Map content titles (using current Id properties)
            var contentLookup = new Dictionary<Guid, (string Title, string Type)>();

            var vIds = pageItems.Where(x => x.ContentType == ContentKind.Video).Select(x => x.ContentId).Distinct().ToList();
            if (vIds.Count > 0)
            {
                var kv = await _db.Videos.Where(v => vIds.Contains(v.Id))
                    .Select(v => new { v.Id, v.Title })
                    .ToListAsync();
                foreach (var row in kv) contentLookup[row.Id] = (Title: row.Title, Type: "Video");
            }

            var aIds = pageItems.Where(x => x.ContentType == ContentKind.Article).Select(x => x.ContentId).Distinct().ToList();
            if (aIds.Count > 0)
            {
                var ka = await _db.Articles.Where(a => aIds.Contains(a.Id))
                    .Select(a => new { a.Id, a.Title })
                    .ToListAsync();
                foreach (var row in ka) contentLookup[row.Id] = (Title: row.Title, Type: "Article");
            }

            var pIds = pageItems.Where(x => x.ContentType == ContentKind.Podcast).Select(x => x.ContentId).Distinct().ToList();
            if (pIds.Count > 0)
            {
                var kp = await _db.Podcasts.Where(p => pIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.Title })
                    .ToListAsync();
                foreach (var row in kp) contentLookup[row.Id] = (Title: row.Title, Type: "Podcast");
            }

            // Map user display names
            var userIds = pageItems.Select(x => x.UserId).Distinct().ToList();
            var users = userIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await _db.Users
                    .Where(u => userIds.Contains(u.UserId))
                    .ToDictionaryAsync(
                        u => u.UserId,
                        u => string.IsNullOrWhiteSpace(u.FullName) ? u.UserName : u.FullName
                    );

            var items = pageItems.Select(x =>
            {
                // ✅ Keep tuple NAMEs by naming the fallback literal as well
                var titleType = contentLookup.TryGetValue(x.ContentId, out var tt)
                    ? tt
                    : (Title: "Content", Type: x.ContentType.ToString());

                var username = users.TryGetValue(x.UserId, out var name) ? name : "User";

                return new AdminCommentRowDto
                {
                    CommentId = x.CommentId,
                    ContentId = x.ContentId,
                    ContentType = titleType.Type,
                    ContentTitle = titleType.Title,
                    Username = username,
                    Body = x.Body,
                    IsReviewed = x.IsReviewed,
                    CreatedAt = x.CreatedAt
                };
            }).ToList();

            var nextCursor = items.Count == limit ? items[^1].CommentId.ToString() : null;

            return new PagedAdminCommentsDto
            {
                Items = items,
                NextCursor = nextCursor
            };
        }

        public async Task<bool> MarkCommentReviewedAsync(Guid commentId, Guid reviewerUserId)
        {
            var now = DateTime.UtcNow;

            var n = await _db.Comments
                .Where(c => c.CommentId == commentId && !c.IsDeleted)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.IsReviewed, true)
                    .SetProperty(c => c.ReviewedByUserId, reviewerUserId)
                    .SetProperty(c => c.ReviewedAt, now)
                );

            return n > 0;
        }

        public async Task<GrowthSeriesDto> GetGrowthAsync(Guid adminUserId, string metric, int weeks)
        {
            weeks = Math.Clamp(weeks, 1, 52);
            var end = DateTime.UtcNow;
            var start = end.AddDays(-7 * weeks);

            // Pull content IDs owned by admin
            var vIds = await _db.Videos.Where(v => v.CreatedByUserId == adminUserId).Select(v => v.Id).ToListAsync();
            var aIds = await _db.Articles.Where(a => a.CreatedByUserId == adminUserId).Select(a => a.Id).ToListAsync();
            var pIds = await _db.Podcasts.Where(p => p.CreatedByUserId == adminUserId).Select(p => p.Id).ToListAsync();

            // Map metric to event type string
            string metricKey = (metric ?? "views").ToLowerInvariant();
            string[] includeTypes = metricKey switch
            {
                "likes" => new[] { "Like" },
                "comments" => new[] { "Comment" },
                "subscriptions" => new[] { "Subscribe" },
                _ => new[] { "View" }
            };

            // Filter events in DB, but do bucketing IN MEMORY to avoid local function in expression tree
            var evTimes = await _db.ContentEngagementEvents
                .Where(e => e.OccurredAt >= start && e.OccurredAt <= end)
                .Where(e =>
                    (e.ContentType == ContentKind.Video && vIds.Contains(e.ContentId)) ||
                    (e.ContentType == ContentKind.Article && aIds.Contains(e.ContentId)) ||
                    (e.ContentType == ContentKind.Podcast && pIds.Contains(e.ContentId))
                )
                .Where(e => includeTypes.Contains(e.EventType.ToString()))
                .Select(e => e.OccurredAt)
                .ToListAsync();

            // Build week buckets (Mon-start)
            var weekStarts = Enumerable.Range(0, weeks)
                .Select(i => StartOfWeek(end.AddDays(-7 * (weeks - 1 - i))))
                .ToList();

            var labels = weekStarts.Select(d => $"Week of {d:MMM dd, yyyy}").ToList();
            var dict = weekStarts.ToDictionary(d => d, _ => 0L);

            foreach (var ts in evTimes)
            {
                var wk = StartOfWeek(ts);
                if (dict.ContainsKey(wk)) dict[wk] += 1;
            }

            return new GrowthSeriesDto
            {
                Labels = labels,
                Counts = weekStarts.Select(d => dict[d]).ToList()
            };

            // Local helper (client side only)
            static DateTime StartOfWeek(DateTime dtUtc)
            {
                var dt = DateTime.SpecifyKind(dtUtc, DateTimeKind.Utc);
                int diff = (7 + (int)dt.DayOfWeek - (int)DayOfWeek.Monday) % 7;
                return new DateTime(dt.Year, dt.Month, dt.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(-diff);
            }
        }
    }
}