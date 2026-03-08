using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        Task<User?> GetByIdAsync(Guid id);

        /// <summary>
        /// Fetch user by email. Implementations should normalize (trim+lower) defensively.
        /// </summary>
        Task<User?> GetByEmailAsync(string email);

        /// <summary>
        /// Returns true if a user with the given email exists.
        /// </summary>
        Task<bool> EmailExistsAsync(string email);

        Task<IEnumerable<User>> GetAllAsync();

        Task<User> AddAsync(User user);

        Task UpdateAsync(User user);

        /// <summary>
        /// Reset password using email + security answer (city). Returns false if not matched.
        /// </summary>
        Task<bool> ResetPasswordWithSecurityAsync(
            string email,
            string city,
            string newPasswordHash,
            CancellationToken ct = default);
    }
}