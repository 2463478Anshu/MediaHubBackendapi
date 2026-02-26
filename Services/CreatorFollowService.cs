using System.Security.Authentication;
using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public class CreatorFollowService : ICreatorFollowService
    {
        private readonly ICreatorFollowRepository _repo;
        private readonly AppDbContext _db;

        public CreatorFollowService(ICreatorFollowRepository repo, AppDbContext db)
        {
            _repo = repo;
            _db = db;
        }

        private static void EnsureNotAdmin(string role)
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                throw new AuthenticationException("Admins are not allowed to follow creators.");
        }

        private static void EnsureNotSelf(Guid creatorUserId, Guid followerUserId)
        {
            if (creatorUserId == followerUserId)
                throw new InvalidOperationException("You cannot follow yourself.");
        }

        private async Task<string> GetDisplayNameAsync(Guid userId)
        {
            var u = await _db.Users
                .Where(x => x.UserId == userId)
                .Select(x => new { x.FullName, x.UserName })
                .FirstOrDefaultAsync();

            if (u == null) return string.Empty;
            if (!string.IsNullOrWhiteSpace(u.FullName)) return u.FullName;
            return u.UserName ?? string.Empty;
        }

        public async Task<bool> FollowAsync(Guid creatorUserId, Guid followerUserId, string role)
        {
            EnsureNotAdmin(role);
            EnsureNotSelf(creatorUserId, followerUserId);

            await using var tx = await _db.Database.BeginTransactionAsync();

            var existing = await _repo.GetFollowAsync(creatorUserId, followerUserId);
            if (existing != null)
            {
                // already following → idempotent
                return false;
            }

            await _repo.AddFollowAsync(new CreatorFollow
            {
                Id = Guid.NewGuid(),
                CreatorUserId = creatorUserId,
                FollowerUserId = followerUserId,
                CreatedAt = DateTime.UtcNow
            });

            var counter = await _repo.GetOrCreateCreatorCounterAsync(creatorUserId);
            counter.SubscribersCount += 1;
            counter.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        public async Task<bool> UnfollowAsync(Guid creatorUserId, Guid followerUserId, string role)
        {
            EnsureNotAdmin(role);
            EnsureNotSelf(creatorUserId, followerUserId);

            await using var tx = await _db.Database.BeginTransactionAsync();

            var existing = await _repo.GetFollowAsync(creatorUserId, followerUserId);
            if (existing == null)
            {
                // not following → idempotent
                return false;
            }

            _repo.RemoveFollow(existing);

            var counter = await _repo.GetOrCreateCreatorCounterAsync(creatorUserId);
            if (counter.SubscribersCount > 0) counter.SubscribersCount -= 1;
            counter.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        public async Task<CreatorSummaryDto> GetCreatorSummaryAsync(Guid creatorUserId, Guid? currentUserId)
        {
            var name = await GetDisplayNameAsync(creatorUserId);

            var counter = await _repo.GetCreatorCounterAsync(creatorUserId)
                          ?? new CreatorEngagementCounter
                          {
                              CreatorUserId = creatorUserId,
                              SubscribersCount = 0
                          };

            bool? followed = null;
            if (currentUserId.HasValue)
            {
                followed = await _repo.IsFollowingAsync(creatorUserId, currentUserId.Value);
            }

            return new CreatorSummaryDto
            {
                CreatorUserId = creatorUserId,
                CreatorName = name,
                Subscribers = counter.SubscribersCount,
                FollowedByCurrentUser = followed
            };
        }
    }
}