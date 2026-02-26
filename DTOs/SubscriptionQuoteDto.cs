namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class SubscriptionQuoteDto
    {
        public string Plan { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }   // Calculated by server (UTC)
        public DateTime EndDate { get; set; }     // Calculated by server (UTC)

        public decimal Amount { get; set; }       // Price based on plan
        public string Currency { get; set; } = "INR";
    }
}