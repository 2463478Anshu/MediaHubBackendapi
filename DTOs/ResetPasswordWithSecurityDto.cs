using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    /// <summary>
    /// Single-step reset: verify security answer (City) and set the new password in one request.
    /// </summary>
    public class ResetPasswordWithSecurityDto
    {
        [Required, EmailAddress]
        public required string Email { get; set; }

        /// <summary>
        /// Security answer: City of birth (or city provided at sign-up).
        /// </summary>
        [Required]
        public required string City { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        [RegularExpression(@"^(?=.*\d).{6,}$", ErrorMessage = "Password must include at least one number.")]
        public required string NewPassword { get; set; }
    }
}