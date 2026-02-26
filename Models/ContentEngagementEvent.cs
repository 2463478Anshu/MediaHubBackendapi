// Models/ContentEngagementEvent.cs
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public enum EngagementEventType { View = 0, Like = 1, Comment = 2, Subscribe = 3, Unsubscribe = 4 }

    [Index(nameof(ContentType), nameof(ContentId), nameof(OccurredAt))]
    [Index(nameof(ActorUserId), nameof(OccurredAt))]
    public class ContentEngagementEvent
    {
        [Key] public Guid Id { get; set; }

        [Required] public ContentKind ContentType { get; set; }
        [Required] public Guid ContentId { get; set; }

        // Who did the action (nullable if you ever want anonymous views in future)
        public Guid? ActorUserId { get; set; }

        [Required] public EngagementEventType EventType { get; set; }

        [Required] public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

        // Lightweight guard for accidental replays (optional)
        [MaxLength(100)]
        public string? IdempotencyKey { get; set; }
    }
}