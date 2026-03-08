namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class SearchItemDto
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = "";   // "video" | "podcast" | "article"
        public string Title { get; set; } = "";
        public string? Category { get; set; }
        public bool Premium { get; set; }
        public DateTime CreatedAt { get; set; }

        // Extra per-type fields used by the UI:
        //  Video:   { FilePath }
        //  Podcast: { Duration, CoverImagePath, FilePath, Description? }
        //  Article: { FileName, OriginalFileName, Content? }
        public object? Extra { get; set; }
    }

    public class SearchResultDto
    {
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<SearchItemDto> Items { get; set; } = new();
    }
}