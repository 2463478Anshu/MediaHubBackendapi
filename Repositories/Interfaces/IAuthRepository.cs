using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        Task<User?> GetByIdAsync(Guid id);
        Task<User?> GetByEmailAsync(string email);
        Task<IEnumerable<User>> GetAllAsync();
        Task<User> AddAsync(User user);
        Task UpdateAsync(User user);
        Task<bool> ResetPasswordWithSecurityAsync(
            string email,
            string city,
            string newPasswordHash,
            CancellationToken ct = default);
    }
}