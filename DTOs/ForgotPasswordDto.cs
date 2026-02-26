using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        public required string Email { get; set; }
        [Required]
        public required string City{ get; set; }
    }
}
