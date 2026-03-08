// DTOs/PodcastDto.cs
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class PodcastDto
    {
        [Required, MaxLength(150)]
        public required string Title { get; set; }

        [Required, MaxLength(1000)]
        public required string Description { get; set; }

        // Closed set enforced by FluentValidation
        [Required, MaxLength(50)]
        public required string Category { get; set; }

        public required bool Premium { get; set; }

        // Audio (mp3/m4a/wav)
        [Required]
        public required IFormFile File { get; set; }

        // 🔴 Cover image now mandatory (png/jpg/jpeg/webp)
        [Required]
        public required IFormFile CoverImage { get; set; }
    }
}