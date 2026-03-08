namespace DigContMngtAndSubsPtfrmApi.Services.Interfaces
{
    public enum RegisterStatus { Success, EmailAlreadyExists, InvalidRole }
    public record RegisterResult(RegisterStatus Status, Guid? UserId = null);

    // ✅ New: login result types
    public enum AuthStatus { Success, UserNotFound, InvalidPassword /*, LockedOut*/ }
    public record AuthResult(AuthStatus Status, string? Token = null, Guid? UserId = null);

    public interface IAuthService
    {
        Task<RegisterResult> RegisterAsync(DigContMngtAndSubsPtfrmApi.DTOs.RegisterDto dto, CancellationToken ct = default);

        // ✅ New: login contract
        Task<AuthResult> LoginAsync(DigContMngtAndSubsPtfrmApi.DTOs.LoginDto dto, CancellationToken ct = default);
    }
}