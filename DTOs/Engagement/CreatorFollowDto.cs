using System;

namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public class CreatorFollowDto
    {
        public Guid CreatorUserId { get; set; }
        public string CreatorName { get; set; } = string.Empty;  // Admin’s FullName or fallback to UserName
        public Guid FollowerUserId { get; set; }
        public string FollowerName { get; set; } = string.Empty; // Follower’s FullName or fallback
        public DateTime CreatedAt { get; set; }
    }
}