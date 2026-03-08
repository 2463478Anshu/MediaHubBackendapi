// DTOs/RegisterDto.cs
using System.ComponentModel.DataAnnotations;

namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class RegisterDto
    {
        [Required, MaxLength(20)]
        public required string UserName { get; set; }

        [Required, MaxLength(100)]
        public required string FullName { get; set; }

        [Required, EmailAddress, MaxLength(256)]
        public required string Email { get; set; }

        [Required, MinLength(6), MaxLength(100)]
        public required string Password { get; set; }

        [Required] // We'll enforce allowed values via FluentValidation
        public required string Role { get; set; }

        [Required, MaxLength(100)]
        public required string City { get; set; }
    }
}
