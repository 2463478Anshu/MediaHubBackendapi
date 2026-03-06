using System.Security.Authentication;
using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;   // <--- add

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public class EngagementService : IEngagementService
    {
        private readonly IEngagementRepository _repo;
        private readonly AppDbContext _db;
        private readonly ICreatorFollowRepository _creatorRepo;
        private readonly IMemoryCache _cache; // <--- add

        // cooldown: do not count another view from the same user for the same content for 30 minutes
        private static readonly TimeSpan ViewCooldown = TimeSpan.FromMinutes(10);
        // threshold: only increment if watchedSeconds >= 10
        private const int ViewThresholdSeconds = 10;

        public EngagementService(
            IEngagementRepository repo,
            AppDbContext db,
            ICreatorFollowRepository creatorRepo,
            IMemoryCache cache) // <--- add
        {
            _repo = repo;
            _db = db;
            _creatorRepo = creatorRepo;
            _cache = cache; // <--- add
        }

        private static void EnsureNotAdmin(string role)
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                throw new AuthenticationException("Admins are not allowed to perform engagement actions.");
        }

        private async Task EnsureContentExists(ContentKind type, Guid contentId)
        {
            if (!await _repo.ContentExistsAsync(type, contentId))
                throw new KeyNotFoundException("Content not found.");
        }

        public async Task<bool> LikeAsync(ContentKind type, Guid contentId, Guid userId, string role)
        {
            EnsureNotAdmin(role);
            await EnsureContentExists(type, contentId);

            await using var tx = await _db.Database.BeginTransactionAsync();

            var existing = await _repo.GetLikeAsync(type, contentId, userId);
            if (existing != null) return false;

            await _repo.AddLikeAsync(new Like
            {
                Id = Guid.NewGuid(),
                ContentType = type,
                ContentId = contentId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            });

            var counter = await _repo.GetOrCreateCounterAsync(type, contentId);
            counter.LikesCount += 1;
            counter.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        public async Task<bool> UnlikeAsync(ContentKind type, Guid contentId, Guid userId, string role)
        {
            EnsureNotAdmin(role);
            await EnsureContentExists(type, contentId);

            await using var tx = await _db.Database.BeginTransactionAsync();

            var existing = await _repo.GetLikeAsync(type, contentId, userId);
            if (existing == null) return false;

            _repo.RemoveLike(existing);

            var counter = await _repo.GetOrCreateCounterAsync(type, contentId);
            if (counter.LikesCount > 0) counter.LikesCount -= 1;
            counter.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        // ---------------------------
        // VIEWS (updated: 10s threshold + 30m cooldown, no DB model changes)
        // ---------------------------
        public async Task AddViewAsync(ContentKind type, Guid contentId, Guid userId, string role, int watchedSeconds)
        {
            EnsureNotAdmin(role);
            await EnsureContentExists(type, contentId);

            // Only count if client reports they've watched >= 10s
            if (watchedSeconds < ViewThresholdSeconds)
                return;

            // Cooldown key per user/content (prevents duplicate increments within window)
            var cacheKey = $"view:{type}:{contentId}:{userId}:10s";

            // If we've already counted within cooldown, do nothing
            if (_cache.TryGetValue(cacheKey, out _))
                return;

            // Otherwise increment and set cooldown
            await _repo.IncrementViewsAsync(type, contentId);

            _cache.Set(cacheKey, true, ViewCooldown);
        }

        public async Task<Guid> AddCommentAsync(ContentKind type, Guid contentId, Guid userId, string role, string body)
        {
            EnsureNotAdmin(role);
            await EnsureContentExists(type, contentId);
            if (string.IsNullOrWhiteSpace(body)) throw new ArgumentException("Comment body cannot be empty.");

            await using var tx = await _db.Database.BeginTransactionAsync();

            var comment = new Comment
            {
                CommentId = Guid.NewGuid(),
                ContentType = type,
                ContentId = contentId,
                UserId = userId,
                Body = body.Trim(),
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };
            await _repo.AddCommentAsync(comment);

            var counter = await _repo.GetOrCreateCounterAsync(type, contentId);
            counter.CommentsCount += 1;
            counter.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
            return comment.CommentId;
        }

        public async Task<bool> DeleteCommentAsync(Guid commentId, Guid userId, string role)
        {
            // Admins are allowed to moderate (delete) any comment.
            // Non-admins can delete only their own comments.
            var isAdmin = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);

            await using var tx = await _db.Database.BeginTransactionAsync();

            var comment = await _repo.GetCommentAsync(commentId);
            if (comment == null || comment.IsDeleted)
                return false;

            if (!isAdmin && comment.UserId != userId)
                throw new UnauthorizedAccessException("Only the author can delete the comment.");

            comment.IsDeleted = true;

            var counter = await _repo.GetOrCreateCounterAsync(comment.ContentType, comment.ContentId);
            if (counter.CommentsCount > 0)
                counter.CommentsCount -= 1;
            counter.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        public async Task<EngagementSummaryDto> GetSummaryAsync(ContentKind type, Guid contentId, Guid? currentUserId)
        {
            await EnsureContentExists(type, contentId);

            // 1) Content counters (likes/comments/views)
            var counter = await _repo.GetCounterAsync(type, contentId)
                          ?? new ContentEngagementCounter
                          {
                              ContentType = type,
                              ContentId = contentId,
                              LikesCount = 0,
                              CommentsCount = 0,
                              ViewsCount = 0,
                              SubscribersCount = 0
                          };

            bool? liked = null;
            if (currentUserId.HasValue)
            {
                liked = await _repo.IsLikedByAsync(type, contentId, currentUserId.Value);
            }

            // 2) Resolve the creator/uploader of this content
            Guid creatorUserId = type switch
            {
                ContentKind.Video => await _db.Videos
                    .Where(v => v.Id == contentId)
                    .Select(v => v.CreatedByUserId)
                    .FirstAsync(),
                ContentKind.Podcast => await _db.Podcasts
                    .Where(p => p.Id == contentId)
                    .Select(p => p.CreatedByUserId)
                    .FirstAsync(),
                ContentKind.Article => await _db.Articles
                    .Where(a => a.Id == contentId)
                    .Select(a => a.CreatedByUserId)
                    .FirstAsync(),
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };

            // 3) Creator name
            var creatorName = await _db.Users
                .Where(u => u.UserId == creatorUserId)
                .Select(u => string.IsNullOrWhiteSpace(u.FullName) ? (u.UserName ?? string.Empty) : u.FullName)
                .FirstOrDefaultAsync() ?? string.Empty;

            // 4) Creator subscribers
            var creatorCounter = await _db.CreatorEngagementCounters
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CreatorUserId == creatorUserId);

            // 5) Follow status
            bool? followingCreator = null;
            if (currentUserId.HasValue)
            {
                followingCreator = await _creatorRepo.IsFollowingAsync(creatorUserId, currentUserId.Value);
            }

            // 6) Build response
            return new EngagementSummaryDto
            {
                ContentId = contentId,
                ContentType = type,
                Likes = counter.LikesCount,
                Comments = counter.CommentsCount,
                Views = counter.ViewsCount,

                CreatorUserId = creatorUserId,
                CreatorName = creatorName,
                CreatorSubscribers = creatorCounter?.SubscribersCount ?? 0,
                SubscribedToCreatorByCurrentUser = followingCreator,

                LikedByCurrentUser = liked
            };
        }

        public async Task<PagedCommentsDto> GetCommentsAsync(ContentKind type, Guid contentId, int pageSize, string? afterCursor)
        {
            await EnsureContentExists(type, contentId);

            DateTime? after = null;
            if (!string.IsNullOrWhiteSpace(afterCursor) && long.TryParse(afterCursor, out var ticks))
                after = new DateTime(ticks, DateTimeKind.Utc);

            var comments = new List<Comment>();
            DateTime? lastTs = null;
            await foreach (var c in _repo.GetCommentsAsync(type, contentId, after, pageSize))
            {
                comments.Add(c);
                lastTs = c.CreatedAt;
            }

            var userIds = comments.Select(c => c.UserId).Distinct().ToList();

            var namesById = await _db.Users
                .Where(u => userIds.Contains(u.UserId))
                .Select(u => new { u.UserId, u.FullName, u.UserName })
                .ToDictionaryAsync(
                    x => x.UserId,
                    x => string.IsNullOrWhiteSpace(x.FullName)
                            ? (x.UserName ?? string.Empty)
                            : x.FullName
                );

            var items = comments.Select(c => new CommentDto
            {
                CommentId = c.CommentId,
                UserId = c.UserId,
                AuthorName = namesById.TryGetValue(c.UserId, out var nm) && !string.IsNullOrWhiteSpace(nm)
                                ? nm
                                : c.UserId.ToString(),
                Body = c.Body,
                CreatedAt = c.CreatedAt,
                IsDeleted = c.IsDeleted
            }).ToList();

            return new PagedCommentsDto
            {
                Items = items,
                PageSize = pageSize,
                HasMore = items.Count == pageSize,
                NextCursor = lastTs.HasValue ? lastTs.Value.Ticks.ToString() : null
            };
        }
    }
}
