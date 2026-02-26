namespace DigContMngtAndSubsPtfrmApi.Dtos.Library
{
    /// <summary>
    /// Internal filter carrier parsed from query params.
    /// </summary>
    public sealed class AdminLibraryFilter
    {
        /// <summary>"All" | "Video" | "Article" | "Podcast"</summary>
        public string Type { get; init; } = "All";

        /// <summary>Free-text search (title, file name, category, id).</summary>
        public string? Q { get; init; }

        /// <summary>Exact category match (case-insensitive).</summary>
        public string? Category { get; init; }

        /// <summary>Page size (1..100).</summary>
        public int Limit { get; init; } = 50;

        /// <summary>Opaque cursor from previous page.</summary>
        public string? After { get; init; }
    }
}