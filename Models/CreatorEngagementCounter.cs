using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    /// <summary>
    /// Denormalized counters for each creator (fast reads).
    /// Rebuildable from CreatorFollow table.
    /// </summary>
    [Index(nameof(CreatorUserId), IsUnique = true)]
    public class CreatorEngagementCounter
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid CreatorUserId { get; set; }

        public long SubscribersCount { get; set; } = 0;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Optimistic concurrency token.</summary>
        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}