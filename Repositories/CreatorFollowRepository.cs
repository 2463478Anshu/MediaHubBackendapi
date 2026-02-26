using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Repositories
{
    public class CreatorFollowRepository : ICreatorFollowRepository
    {
        private readonly AppDbContext _db;

        public CreatorFollowRepository(AppDbContext db) => _db = db;

        public Task<CreatorFollow?> GetFollowAsync(Guid creatorUserId, Guid followerUserId) =>
            _db.CreatorFollows.FirstOrDefaultAsync(f =>
                f.CreatorUserId == creatorUserId && f.FollowerUserId == followerUserId);

        public async Task AddFollowAsync(CreatorFollow follow) =>
            await _db.CreatorFollows.AddAsync(follow);

        public void RemoveFollow(CreatorFollow follow) =>
            _db.CreatorFollows.Remove(follow);

        public Task<bool> IsFollowingAsync(Guid creatorUserId, Guid followerUserId) =>
            _db.CreatorFollows.AnyAsync(f =>
                f.CreatorUserId == creatorUserId && f.FollowerUserId == followerUserId);

        public async Task<CreatorEngagementCounter> GetOrCreateCreatorCounterAsync(Guid creatorUserId)
        {
            var counter = await _db.CreatorEngagementCounters
                .FirstOrDefaultAsync(c => c.CreatorUserId == creatorUserId);

            if (counter == null)
            {
                counter = new CreatorEngagementCounter
                {
                    Id = Guid.NewGuid(),
                    CreatorUserId = creatorUserId,
                    SubscribersCount = 0,
                    UpdatedAt = DateTime.UtcNow
                };
                await _db.CreatorEngagementCounters.AddAsync(counter);
            }

            return counter;
        }

        public Task<CreatorEngagementCounter?> GetCreatorCounterAsync(Guid creatorUserId) =>
            _db.CreatorEngagementCounters.FirstOrDefaultAsync(c => c.CreatorUserId == creatorUserId);

        public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
            _db.SaveChangesAsync(ct);
    }
}