using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Repositories
{
    public class SubscriptionRepository : ISubscriptionRepository
    {
        private readonly AppDbContext _db;

        public SubscriptionRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<Subscription?> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            return await _db.Subscriptions
                .AsNoTracking()
                .Where(s =>
                    s.UserId == userId &&
                    s.Status == SubscriptionStatus.Active &&
                    s.EndDate >= now)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<Subscription?> GetLatestByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            return await _db.Subscriptions
                .AsNoTracking()
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<IEnumerable<Subscription>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            return await _db.Subscriptions
                .AsNoTracking()
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.StartDate)
                .ToListAsync(ct);
        }

        public async Task AddAsync(Subscription entity, CancellationToken ct = default)
        {
            await _db.Subscriptions.AddAsync(entity, ct);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateAsync(Subscription entity, CancellationToken ct = default)
        {
            _db.Subscriptions.Update(entity);
            await _db.SaveChangesAsync(ct);
        }
    }
}