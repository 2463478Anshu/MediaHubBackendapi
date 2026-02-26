using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class RegisterDto
    {
        [Required]
        public required string UserName { get; set; }
        [Required]
        public required string FullName { get; set; }
        [Required]
        public required string Email { get; set; }
        [Required]
        public required string Password { get; set; }
        [Required]
        public required string Role { get; set; }
        [Required]
        public required string City { get; set; }
    }
}
