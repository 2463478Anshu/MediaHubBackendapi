using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public enum PlanType
    {
        Individual = 0,
        Monthly = 1,
        Yearly = 2
    }

    public enum SubscriptionStatus
    {
        Pending = 0,
        Active = 1,
        Canceled = 2,
        Expired = 3
    }

    public class Subscription
    {
        [Key]
        public Guid SubscriptionId { get; set; }

        [Required]
        public Guid UserId { get; set; }          // FK column

        // (Optional but recommended) navigation – EF conventions will pick FK by name.
        public User? User { get; set; }

        [Required]
        public PlanType Plan { get; set; }

        [Required]
        public DateTime StartDate { get; set; }  // UTC

        [Required]
        public DateTime EndDate { get; set; }    // UTC

        [Required]
        public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public string Currency { get; set; } = "INR";

        public string? PaymentReference { get; set; }

        public bool AutoRenew { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
