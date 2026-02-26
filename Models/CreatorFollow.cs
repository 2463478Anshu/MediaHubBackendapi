using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    /// <summary>
    /// Follower → Creator relation (subscribe to the uploader/admin).
    /// Unique on (CreatorUserId, FollowerUserId).
    /// </summary>
    [Index(nameof(CreatorUserId), nameof(FollowerUserId), IsUnique = true)]
    public class CreatorFollow
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>Uploader/Admin being followed.</summary>
        [Required]
        public Guid CreatorUserId { get; set; }

        /// <summary>The audience user who follows the creator.</summary>
        [Required]
        public Guid FollowerUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}