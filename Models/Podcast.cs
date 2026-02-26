using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public class Podcast
    {
        public Guid Id { get; set; }                // Primary Key
        public required string Title { get; set; }
        public required string Description { get; set; }
        public required string Category { get; set; }
        public required bool Premium { get; set; }
        public required int Duration { get; set; }
        public required string FileName { get; set; }
        public required string FilePath { get; set; }
        public string? CoverImagePath { get; set; }
        public DateTime CreatedAt { get; set; }

        // Kept as scalar (no FK mapping)
        public required string CreatedBy { get; set; }

        [Required]
        public Guid CreatedByUserId { get; set; }
    }
}