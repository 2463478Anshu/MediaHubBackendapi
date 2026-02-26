namespace DigContMngtAndSubsPtfrmApi.Dtos.Library
{
    /// <summary>
    /// Unified media library card for Videos, Articles, Podcasts.
    /// </summary>
    public sealed class AdminLibraryItemDto
    {
        /// <summary>Content Id.</summary>
        public Guid Id { get; init; }

        /// <summary>Literal type: "Video" | "Article" | "Podcast".</summary>
        public string Type { get; init; } = default!;

        /// <summary>Display title.</summary>
        public string Title { get; init; } = default!;

        /// <summary>Category or "Uncategorized".</summary>
        public string Category { get; init; } = "Uncategorized";

        /// <summary>Premium flag.</summary>
        public bool Premium { get; init; }

        /// <summary>UTC timestamp of creation (server clock).</summary>
        public DateTime CreatedAt { get; init; }

        /// <summary>
        /// Optional stored filename (e.g., PDF for Article, audio for Podcast).
        /// Null/empty for pure text Articles or Videos without file metadata.
        /// </summary>
        public string? FileName { get; init; }

        /// <summary>
        /// Optional short preview (useful for text Articles).
        /// Server may send a trimmed excerpt or null.
        /// </summary>
        public string? ContentSnippet { get; init; }

        /// <summary>
        /// Client route to open the item (e.g., "/videos/{id}", "/articles/{id}", "/podcast/{id}").
        /// </summary>
        public string ViewPath { get; init; } = default!;
    }
}