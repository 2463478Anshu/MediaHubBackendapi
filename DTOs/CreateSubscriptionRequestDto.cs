using System.ComponentModel.DataAnnotations;
using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    /// <summary>
    /// Payload to confirm and create a subscription after payment succeeds.
    /// </summary>
    public class CreateSubscriptionRequestDto
    {
        [Required]
        public PlanType Plan { get; set; }  // Individual | Monthly | Yearly

        /// <summary>
        /// Optional gateway transaction/reference id (e.g., Razorpay/Stripe id).
        /// For MVP, you can pass a fake string like "demo_txn_001".
        /// </summary>
        public string? PaymentReference { get; set; }


        // ✅ NEW
        public bool AutoRenew { get; set; } = false;

    }
}