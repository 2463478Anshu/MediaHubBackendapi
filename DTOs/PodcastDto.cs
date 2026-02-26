namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class PodcastDto
    {
        public required string Title { get; set; }
        public required string Description { get; set; }
        public required string Category { get; set; }
        public required bool Premium { get; set; }
        public required IFormFile File { get; set; }
        public IFormFile? CoverImage { get; set; }
    }
}