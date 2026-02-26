using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Repositories
{
    public class AuthRepository : IAuthRepository
    {
        private readonly AppDbContext _context;

        public AuthRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByIdAsync(Guid id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            return await _context.Users.ToListAsync();
        }

        public async Task<User> AddAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ResetPasswordWithSecurityAsync(
            string email,
            string city,
            string newPasswordHash,
            CancellationToken ct = default)
        {
            var emailNorm = email.Trim().ToLowerInvariant();
            var cityNorm = city.Trim().ToLowerInvariant();

            // Find active user by email (case-insensitive)
            var user = await _context.Users
                .Where(u => u.IsActive && u.Email.ToLower() == emailNorm)
                .FirstOrDefaultAsync(ct);

            if (user is null)
                return false;

            // Compare stored city (normalized)
            var storedCityNorm = (user.City ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.Equals(storedCityNorm, cityNorm, StringComparison.Ordinal))
                return false;

            user.PasswordHash = newPasswordHash;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);
            return true;
        }
    }
}