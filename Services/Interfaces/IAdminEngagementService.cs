using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public interface IAdminEngagementService
    {
        Task<AdminEngagementSummaryDto> GetAdminSummaryAsync(Guid adminUserId, string? type = "All");

        Task<PagedAdminCommentsDto> GetAdminCommentsAsync(
            Guid adminUserId, int limit = 50, string? after = null);

        Task<bool> MarkCommentReviewedAsync(Guid commentId, Guid reviewerUserId);

        Task<GrowthSeriesDto> GetGrowthAsync(Guid adminUserId, string metric, int weeks);
    }
}