namespace DigContMngtAndSubsPtfrmApi.Dtos.Engagement
{
    /// <summary>
    /// Reserved for future use if you switch to POST body.
    /// For now, subscribe/unsubscribe uses creatorUserId from the route.
    /// </summary>
    public class CreatorFollowRequest
    {
        public System.Guid CreatorUserId { get; set; }
    }
}