using System;
using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    /// <summary>
    /// Summary of engagement for a content item, plus creator follow status.
    /// Likes/Comments remain per content.
    /// Subscriptions are per creator (like YouTube).
    /// </summary>
    public class EngagementSummaryDto
    {
        // Content
        public Guid ContentId { get; set; }
        public ContentKind ContentType { get; set; }

        public long Likes { get; set; }
        public long Comments { get; set; }

        public long Views { get; set; }

        // --- CREATOR (new) ---
        public Guid CreatorUserId { get; set; }
        public string CreatorName { get; set; } = string.Empty;

        /// <summary>
        /// Creator’s total subscribers (optional; populate if you keep a counter per creator).
        /// </summary>
        public long CreatorSubscribers { get; set; } = 0;

        /// <summary>
        /// Whether the current user follows this creator.
        /// </summary>
        public bool? SubscribedToCreatorByCurrentUser { get; set; }

        // (Kept for convenience)
        public bool? LikedByCurrentUser { get; set; }
    }
}