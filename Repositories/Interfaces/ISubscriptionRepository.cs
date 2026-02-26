using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.Repositories.Interfaces
{
    public interface ISubscriptionRepository
    {
        /// <summary>
        /// Returns the active subscription for the user (Status=Active and EndDate >= UtcNow), or null if none.
        /// </summary>
        Task<Subscription?> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default);

        /// <summary>
        /// Returns the latest subscription row (by CreatedAt) for the user, or null if none.
        /// </summary>
        Task<Subscription?> GetLatestByUserIdAsync(Guid userId, CancellationToken ct = default);

        /// <summary>
        /// Returns all subscriptions for a user, ordered by StartDate desc.
        /// </summary>
        Task<IEnumerable<Subscription>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

        /// <summary>
        /// Adds a new subscription and saves changes.
        /// </summary>
        Task AddAsync(Subscription entity, CancellationToken ct = default);

        /// <summary>
        /// Updates an existing subscription and saves changes.
        /// </summary>
        Task UpdateAsync(Subscription entity, CancellationToken ct = default);
    }
}