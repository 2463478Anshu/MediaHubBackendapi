using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class SearchQueryDto
    {
        // User text. Optional if Category is provided; otherwise required.
        [MaxLength(100)]
        public string? Q { get; set; }

        // video | podcast | article | all
        public string? Type { get; set; } = "all";

        // Optional category filter (must be in your whitelist)
        public string? Category { get; set; }

        // Optional free/premium filter
        public bool? Premium { get; set; }

        // Paging & sort
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        // createdAt | title
        public string? SortBy { get; set; } = "createdAt";

        // asc | desc
        public string? SortDir { get; set; } = "desc";
    }
}