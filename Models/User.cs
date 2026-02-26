using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DigContMngtAndSubsPtfrmApi.Models
{
    public class User
    {
        [Key]
        public Guid UserId { get; set; }

        [Required]
        [MaxLength(20, ErrorMessage = "Username cannot exceed 20 characters")]
        public required string UserName { get; set; }

        [Required]
        [MaxLength(100, ErrorMessage = "Full Name cannot exceed 100 characters")]
        public required string FullName { get; set; }

        [Required]
        [EmailAddress(ErrorMessage = "Invalid Email Address!")]
        public required string Email { get; set; }

        [Required]
        public required string PasswordHash { get; set; }

        [Required]
        // Security question- City for password recovery
        public required string City { get; set; }

        // Location used in Edit Profile
        public string? Location { get; set; } = "";

        [Required(ErrorMessage = "User / Admin")]
        public required string Role { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // ✅ New: pointer to the user's CURRENT active subscription (nullable)
        public Guid? CurrentSubscriptionId { get; set; }

        // Optional navigation (useful when including)
        [ForeignKey(nameof(CurrentSubscriptionId))]
        public Subscription? CurrentSubscription { get; set; }
    }
}