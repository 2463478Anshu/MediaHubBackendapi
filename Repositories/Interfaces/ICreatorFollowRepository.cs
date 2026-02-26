using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.Repositories.Interfaces
{
    public interface ICreatorFollowRepository
    {
        Task<CreatorFollow?> GetFollowAsync(Guid creatorUserId, Guid followerUserId);
        Task AddFollowAsync(CreatorFollow follow);
        void RemoveFollow(CreatorFollow follow);

        Task<bool> IsFollowingAsync(Guid creatorUserId, Guid followerUserId);

        Task<CreatorEngagementCounter> GetOrCreateCreatorCounterAsync(Guid creatorUserId);
        Task<CreatorEngagementCounter?> GetCreatorCounterAsync(Guid creatorUserId);

        Task<int> SaveChangesAsync(CancellationToken ct = default);
    }
}