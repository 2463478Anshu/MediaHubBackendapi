using System.Collections.Generic;

namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public class PagedCommentsDto
    {
        public List<CommentDto> Items { get; set; } = new();
        public string? NextCursor { get; set; }
        public int PageSize { get; set; }
        public bool HasMore { get; set; }
    }
}