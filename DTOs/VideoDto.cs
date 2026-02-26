namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class VideoDto
    {
        public required string Title { get; set; }
        public required string Category { get; set; }
        public required bool Premium { get; set; }
        public required IFormFile File { get; set; }
    }
}