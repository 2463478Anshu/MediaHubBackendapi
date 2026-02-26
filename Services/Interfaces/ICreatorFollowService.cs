using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public interface ICreatorFollowService
    {
        Task<bool> FollowAsync(Guid creatorUserId, Guid followerUserId, string role);
        Task<bool> UnfollowAsync(Guid creatorUserId, Guid followerUserId, string role);
        Task<CreatorSummaryDto> GetCreatorSummaryAsync(Guid creatorUserId, Guid? currentUserId);
    }
}