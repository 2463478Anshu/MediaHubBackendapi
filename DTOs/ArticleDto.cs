using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class ArticleDto
    {
        [Required]
        public string Title { get; set; } = default!;

        [Required]
        public string Category { get; set; } = default!;

        [Required]
        public bool Premium { get; set; }

        /// <summary>
        /// Optional PDF upload. If omitted, Content must be supplied.
        /// </summary>
        public IFormFile? File { get; set; }

        /// <summary>
        /// Optional text content. If omitted, File must be supplied.
        /// </summary>
        public string? Content { get; set; }
    }
}