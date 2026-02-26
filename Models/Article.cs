using System;
using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public class Article
    {
        public Guid Id { get; set; }

        public required string Title { get; set; }
        public required string Category { get; set; }
        public bool Premium { get; set; }

        /// <summary>
        /// Stored file name under /uploads/articles (e.g., "b3f9...-doc.pdf").
        /// Null/empty when this is a text-only article.
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// Original client file name (for display or audit).
        /// </summary>
        public string? OriginalFileName { get; set; }

        /// <summary>
        /// Optional article body text (present when user typed content instead of uploading a PDF).
        /// </summary>
        public string? Content { get; set; }

        public DateTime CreatedAt { get; set; }

        public required string CreatedBy { get; set; }
        [Required]
        public Guid CreatedByUserId { get; set; }
    }
}