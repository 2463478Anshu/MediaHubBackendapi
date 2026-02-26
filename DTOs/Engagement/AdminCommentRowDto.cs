namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    public sealed class AdminCommentRowDto
    {
        public Guid CommentId { get; init; }
        public Guid ContentId { get; init; }
        public string ContentType { get; init; } = default!;
        public string ContentTitle { get; init; } = default!;
        public string Username { get; init; } = default!;  // You can map from Users.UserName or FullName
        public string Body { get; init; } = default!;
        public bool IsReviewed { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}