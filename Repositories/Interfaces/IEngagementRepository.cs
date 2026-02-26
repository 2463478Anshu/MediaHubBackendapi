using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using DigContMngtAndSubsPtfrmApi.Models;

public interface IEngagementRepository
{
    // Content checks
    Task<bool> ContentExistsAsync(ContentKind type, Guid contentId);

    // Likes
    Task<Like?> GetLikeAsync(ContentKind type, Guid contentId, Guid userId);
    Task AddLikeAsync(Like like);
    void RemoveLike(Like like);

    // Comments
    Task<Comment?> GetCommentAsync(Guid commentId);
    Task AddCommentAsync(Comment comment);

    // Counters
    Task<ContentEngagementCounter> GetOrCreateCounterAsync(ContentKind type, Guid contentId);
    Task<ContentEngagementCounter?> GetCounterAsync(ContentKind type, Guid contentId);

    // Query helpers
    Task<bool> IsLikedByAsync(ContentKind type, Guid contentId, Guid userId);
    IAsyncEnumerable<Comment> GetCommentsAsync(ContentKind type, Guid contentId, DateTime? after, int pageSize);

    // Save
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    // VIEW
    Task IncrementViewsAsync(ContentKind type, Guid contentId, CancellationToken ct = default);
}
