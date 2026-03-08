// DTOs/VideoDto.cs
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class VideoDto
    {
        [Required, MaxLength(150)]
        public required string Title { get; set; }

        // Category is a closed set; validator will enforce exact allowed values
        [Required, MaxLength(50)]
        public required string Category { get; set; }

        public required bool Premium { get; set; }

        [Required]
        public required IFormFile File { get; set; }

        /// <summary>
        /// Optional list of tags. We validate (<=10, 2-20 chars each, allowed chars, unique case-insensitive).
        /// </summary>
        public List<string>? Tags { get; set; }
    }
}