namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public sealed class AdminEngagementRowDto
    {
        public Guid Id { get; init; }                 // ContentId
        public string Type { get; init; } = default!; // "Video" | "Article" | "Podcast"
        public string Title { get; init; } = default!;
        public string Category { get; init; } = "Uncategorized";
        public DateTime? CreatedAt { get; init; }

        public long Views { get; init; }
        public long Likes { get; init; }
        public long Comments { get; init; }
        public long Subscriptions { get; init; }
    }
}