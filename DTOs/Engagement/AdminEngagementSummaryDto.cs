namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public sealed class AdminEngagementSummaryDto
    {
        public IReadOnlyList<AdminEngagementRowDto> Items { get; init; } = Array.Empty<AdminEngagementRowDto>();
        public long TotalViews { get; init; }
        public long TotalLikes { get; init; }
        public long TotalComments { get; init; }
        public long TotalSubscriptions { get; init; }
        public IReadOnlyList<AdminEngagementRowDto> TopContent { get; init; } = Array.Empty<AdminEngagementRowDto>();
    }
}