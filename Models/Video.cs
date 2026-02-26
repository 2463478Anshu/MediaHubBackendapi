using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public class Video
    {
        public Guid Id { get; set; }

        public required string Title { get; set; }
        public required string Category { get; set; }
        public bool Premium { get; set; }

        public required string FilePath { get; set; }
        public required string FileName { get; set; }

        public DateTime CreatedAt { get; set; }

        public required string CreatedBy { get; set; }
        [Required]
        public Guid CreatedByUserId { get; set; }
    }
}