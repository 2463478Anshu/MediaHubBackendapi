// Models/Subscription.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public enum PlanType { Individual = 0, Monthly = 1, Yearly = 2 }
    public enum SubscriptionStatus { Pending = 0, Active = 1, Canceled = 2, Expired = 3 }

    public class Subscription
    {
        [Key]
        public Guid SubscriptionId { get; set; }

        [Required]
        public Guid UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [EnumDataType(typeof(PlanType))]
        public PlanType Plan { get; set; }

        [Required]
        public DateTime StartDate { get; set; } // UTC

        [Required]
        public DateTime EndDate { get; set; }   // UTC

        [Required]
        [EnumDataType(typeof(SubscriptionStatus))]
        public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, 1_000_000, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [Required]
        [MaxLength(3)]
        [RegularExpression("(?i)INR|USD|EUR", ErrorMessage = "Currency must be INR, USD, or EUR.")]
        public string Currency { get; set; } = "INR";

        [MaxLength(100)]
        public string? PaymentReference { get; set; }

        public bool AutoRenew { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}