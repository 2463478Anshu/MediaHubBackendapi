using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    [Index(nameof(ContentType), nameof(ContentId), IsUnique = true)]
    public class ContentEngagementCounter
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public ContentKind ContentType { get; set; }

        [Required]
        public Guid ContentId { get; set; }

        public long LikesCount { get; set; } = 0;
        public long CommentsCount { get; set; } = 0;
        public long ViewsCount { get; set; } = 0;
        public long SubscribersCount { get; set; } = 0;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}