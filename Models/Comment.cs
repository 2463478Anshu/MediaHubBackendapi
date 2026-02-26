using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    [Index(nameof(ContentType), nameof(ContentId), nameof(CreatedAt))]
    public class Comment
    {
        [Key]
        public Guid CommentId { get; set; }

        [Required]
        public ContentKind ContentType { get; set; }

        [Required]
        public Guid ContentId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required, MaxLength(4000)]
        public required string Body { get; set; }

        public bool IsDeleted { get; set; } = false;


        // ✅ New moderation fields
        public bool IsReviewed { get; set; } = false;
        public Guid? ReviewedByUserId { get; set; }
        public DateTime? ReviewedAt { get; set; }


        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Optional: simple optimistic concurrency to avoid update clobbers
        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}