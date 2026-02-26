
namespace DigContMngtAndSubsPtfrmApi.DTOs
{
    public class UserDto
    {
        public Guid UserId { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;

        public string? Location { get; set; }
    }
}
