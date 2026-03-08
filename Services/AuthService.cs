using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepository _repo;
        private readonly IJwtService _jwt;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IAuthRepository repo, IJwtService jwt, ILogger<AuthService> logger)
        {
            _repo = repo;
            _jwt = jwt;
            _logger = logger;
        }

        public async Task<RegisterResult> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
        {
            var emailNorm = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
            var cityNorm = (dto.City ?? string.Empty).Trim().ToLowerInvariant();

            _logger.LogInformation("Signup attempt for {Email}", emailNorm);

            if (!(dto.Role.Equals("User", StringComparison.OrdinalIgnoreCase) ||
                  dto.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("Invalid role during signup. Email: {Email}, Role: {Role}", emailNorm, dto.Role);
                return new(RegisterStatus.InvalidRole);
            }

            var exists = await _repo.EmailExistsAsync(emailNorm);
            if (exists)
            {
                _logger.LogInformation("Signup rejected: Email already exists. Email: {Email}", emailNorm);
                return new(RegisterStatus.EmailAlreadyExists);
            }

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Email = emailNorm,
                PasswordHash = _jwt.HashPassword(dto.Password),
                Role = dto.Role,
                UserName = dto.UserName,
                FullName = dto.FullName,
                City = cityNorm,
                Location = null,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _repo.AddAsync(user);
                _logger.LogInformation("Signup success. UserId: {UserId}, Email: {Email}", user.UserId, user.Email);
                return new(RegisterStatus.Success, user.UserId);
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogWarning(dbEx, "Signup race hit unique constraint. Email: {Email}", emailNorm);
                return new(RegisterStatus.EmailAlreadyExists);
            }
        }

        // ✅ New: Login
        public async Task<AuthResult> LoginAsync(LoginDto dto, CancellationToken ct = default)
        {
            var emailNorm = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
            _logger.LogInformation("Login attempt for {Email}", emailNorm);

            var user = await _repo.GetByEmailAsync(emailNorm);
            if (user is null)
            {
                _logger.LogInformation("Login failed: user not found. Email: {Email}", emailNorm);
                return new(AuthStatus.UserNotFound);
            }

            var valid = _jwt.VerifyPassword(dto.Password, user.PasswordHash);
            if (!valid)
            {
                _logger.LogWarning("Login failed: invalid password. Email: {Email}", emailNorm);
                return new(AuthStatus.InvalidPassword);
            }

            var token = _jwt.GenerateToken(user);
            _logger.LogInformation("Login success for {Email}", emailNorm);
            return new(AuthStatus.Success, token, user.UserId);
        }
    }
}
