namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class PlanDto
    {
        public string Title { get; set; } = string.Empty;        // "Individual", "Monthly", "Yearly"
        public string BillingLabel { get; set; } = string.Empty; // e.g., "Monthly"
        public string Description { get; set; } = string.Empty;  // Plan benefits
        public decimal Price { get; set; }                       // 149, 219, 899
        public string Currency { get; set; } = "INR";
        public int DurationDays { get; set; }                    // 30 or 365
    }
}
