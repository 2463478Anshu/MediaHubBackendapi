using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class SubscriptionDto
    {
        public Guid SubscriptionId { get; set; }

        public string Plan { get; set; } = string.Empty;     // e.g., "Monthly", "Individual", "Yearly"
        public string Status { get; set; } = string.Empty;   // "Active", "Expired", etc.

        public DateTime StartDate { get; set; }              // UTC
        public DateTime EndDate { get; set; }                // UTC

        public decimal Amount { get; set; }                  // e.g., 149.00
        public string Currency { get; set; } = "INR";        // always INR for now

        public string? PaymentReference { get; set; }

        public bool AutoRenew { get; set; }// transaction ID (optional)
    }
}