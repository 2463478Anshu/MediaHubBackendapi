using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Repositories
{
    public class EngagementRepository : IEngagementRepository
    {
        private readonly AppDbContext _db;

        public EngagementRepository(AppDbContext db) => _db = db;

        public async Task<bool> ContentExistsAsync(ContentKind type, Guid contentId) =>
            type switch
            {
                ContentKind.Video => await _db.Videos.AnyAsync(v => v.Id == contentId),
                ContentKind.Podcast => await _db.Podcasts.AnyAsync(p => p.Id == contentId),
                ContentKind.Article => await _db.Articles.AnyAsync(a => a.Id == contentId),
                _ => false
            };

        // Likes
        public Task<Like?> GetLikeAsync(ContentKind type, Guid contentId, Guid userId) =>
            _db.Likes.FirstOrDefaultAsync(l => l.ContentType == type && l.ContentId == contentId && l.UserId == userId);

        public async Task AddLikeAsync(Like like) => await _db.Likes.AddAsync(like);

        public void RemoveLike(Like like) => _db.Likes.Remove(like);

        // Comments
        public Task<Comment?> GetCommentAsync(Guid commentId) =>
            _db.Comments.FirstOrDefaultAsync(c => c.CommentId == commentId);

        public async Task AddCommentAsync(Comment comment) => await _db.Comments.AddAsync(comment);

        // Counters
        public async Task<ContentEngagementCounter> GetOrCreateCounterAsync(ContentKind type, Guid contentId)
        {
            var counter = await _db.ContentEngagementCounters
                .FirstOrDefaultAsync(c => c.ContentType == type && c.ContentId == contentId);

            if (counter == null)
            {
                counter = new ContentEngagementCounter
                {
                    Id = Guid.NewGuid(),
                    ContentType = type,
                    ContentId = contentId,
                    LikesCount = 0,
                    CommentsCount = 0,
                    ViewsCount = 0, // ensure explicit init
                    // SubscribersCount retained in model/table, but no longer used in UI
                    SubscribersCount = 0,
                    UpdatedAt = DateTime.UtcNow
                };
                await _db.ContentEngagementCounters.AddAsync(counter);
            }

            return counter;
        }

        public Task<ContentEngagementCounter?> GetCounterAsync(ContentKind type, Guid contentId) =>
            _db.ContentEngagementCounters.FirstOrDefaultAsync(c => c.ContentType == type && c.ContentId == contentId);

        public Task<bool> IsLikedByAsync(ContentKind type, Guid contentId, Guid userId) =>
            _db.Likes.AnyAsync(l => l.ContentType == type && l.ContentId == contentId && l.UserId == userId);

        public async IAsyncEnumerable<Comment> GetCommentsAsync(ContentKind type, Guid contentId, DateTime? after, int pageSize)
        {
            var q = _db.Comments.AsNoTracking()
                .Where(c => c.ContentType == type && c.ContentId == contentId && !c.IsDeleted);

            if (after.HasValue) q = q.Where(c => c.CreatedAt > after.Value);

            var results = await q.OrderBy(c => c.CreatedAt).Take(pageSize).ToListAsync();

            foreach (var item in results) yield return item;
        }

        // Views: atomic increment with upsert fallback
        public async Task IncrementViewsAsync(ContentKind type, Guid contentId, CancellationToken ct = default)
        {
            // ContentType is stored as string (EnumToStringConverter), so compare against type.ToString()
            var affected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
UPDATE [ContentEngagementCounters]
SET [ViewsCount] = [ViewsCount] + 1,
    [UpdatedAt] = SYSUTCDATETIME()
WHERE [ContentType] = {type.ToString()} AND [ContentId] = {contentId};
", ct);

            if (affected == 0)
            {
                // Upsert if row doesn't exist yet
                var counter = new ContentEngagementCounter
                {
                    Id = Guid.NewGuid(),
                    ContentType = type,
                    ContentId = contentId,
                    LikesCount = 0,
                    CommentsCount = 0,
                    ViewsCount = 1, // first view
                    SubscribersCount = 0, // ignored by model builder; safe to set
                    UpdatedAt = DateTime.UtcNow
                };

                await _db.ContentEngagementCounters.AddAsync(counter, ct);
                await _db.SaveChangesAsync(ct);
            }
        }

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
    }
}