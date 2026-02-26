namespace DigContMngtAndSubsPtfrmApi.Dtos.Library
{
    /// <summary>
    /// Paged envelope for the admin media library.
    /// </summary>
    public sealed class PagedAdminLibraryDto
    {
        public IReadOnlyList<AdminLibraryItemDto> Items { get; init; } = Array.Empty<AdminLibraryItemDto>();

        /// <summary>
        /// Opaque cursor to fetch the next page. Null means no more items.
        /// </summary>
        public string? NextCursor { get; init; }
    }
}