namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public sealed class PagedAdminCommentsDto
    {
        public IReadOnlyList<AdminCommentRowDto> Items { get; init; } = Array.Empty<AdminCommentRowDto>();
        public string? NextCursor { get; init; }
    }
}