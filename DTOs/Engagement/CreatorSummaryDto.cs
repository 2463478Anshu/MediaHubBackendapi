using System;

namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public class CreatorSummaryDto
    {
        public Guid CreatorUserId { get; set; }
        public string CreatorName { get; set; } = string.Empty;

        public long Subscribers { get; set; } = 0;

        // Whether the requesting (current) user follows this creator
        public bool? FollowedByCurrentUser { get; set; }
    }
}