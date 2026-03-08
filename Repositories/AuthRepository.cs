using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DigContMngtAndSubsPtfrmApi.Repositories
{
    public class AuthRepository : IAuthRepository
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AuthRepository>? _logger;

        public AuthRepository(AppDbContext context, ILogger<AuthRepository>? logger = null)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<User?> GetByIdAsync(Guid id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            var emailNorm = (email ?? string.Empty).Trim().ToLowerInvariant();
            _logger?.LogDebug("GetByEmailAsync lookup for {Email}", emailNorm);

            return await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == emailNorm);
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            var emailNorm = (email ?? string.Empty).Trim().ToLowerInvariant();
            _logger?.LogDebug("EmailExistsAsync check for {Email}", emailNorm);

            return await _context.Users
                .AnyAsync(u => u.Email.ToLower() == emailNorm);
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            return await _context.Users.ToListAsync();
        }

        public async Task<User> AddAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("User added. UserId={UserId}, Email={Email}", user.UserId, user.Email);
            return user;
        }

        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("User updated. UserId={UserId}", user.UserId);
        }

        public async Task<bool> ResetPasswordWithSecurityAsync(
            string email,
            string city,
            string newPasswordHash,
            CancellationToken ct = default)
        {
            var emailNorm = (email ?? string.Empty).Trim().ToLowerInvariant();
            var cityNorm = (city ?? string.Empty).Trim().ToLowerInvariant();

            _logger?.LogInformation("ResetPasswordWithSecurity requested for {Email}", emailNorm);

            var user = await _context.Users
                .Where(u => u.IsActive && u.Email.ToLower() == emailNorm)
                .FirstOrDefaultAsync(ct);

            if (user is null)
            {
                _logger?.LogWarning("ResetPasswordWithSecurity failed: user not found (Email={Email})", emailNorm);
                return false;
            }

            var storedCityNorm = (user.City ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.Equals(storedCityNorm, cityNorm, StringComparison.Ordinal))
            {
                _logger?.LogWarning("ResetPasswordWithSecurity failed: city mismatch (Email={Email})", emailNorm);
                return false;
            }

            user.PasswordHash = newPasswordHash;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);
            _logger?.LogInformation("Password reset successful for {Email}", emailNorm);
            return true;
        }
    }
}
