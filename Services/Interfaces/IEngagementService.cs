using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Models;

public interface IEngagementService
{
    Task<bool> LikeAsync(ContentKind type, Guid contentId, Guid userId, string role);
    Task<bool> UnlikeAsync(ContentKind type, Guid contentId, Guid userId, string role);

    Task<Guid> AddCommentAsync(ContentKind type, Guid contentId, Guid userId, string role, string body);
    Task<bool> DeleteCommentAsync(Guid commentId, Guid userId, string role);

    Task<EngagementSummaryDto> GetSummaryAsync(ContentKind type, Guid contentId, Guid? currentUserId);
    Task<PagedCommentsDto> GetCommentsAsync(ContentKind type, Guid contentId, int pageSize, string? afterCursor);

    // NEW
    Task AddViewAsync(ContentKind type, Guid contentId, Guid userId, string role, int watchedSeconds);

   
}
