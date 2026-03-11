// Services/SubscriptionService.cs
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Services
{
    public class SubscriptionService : ISubscriptionService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<SubscriptionService> _logger;

        public SubscriptionService(AppDbContext db, ILogger<SubscriptionService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Subscription?> GetCurrentAsync(Guid userId, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            return await _db.Subscriptions.AsNoTracking()
                .Where(s => s.UserId == userId && s.Status == SubscriptionStatus.Active && s.EndDate >= now)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<QuoteResult> QuoteAsync(Guid userId, PlanType plan, CancellationToken ct)
        {
            var existing = await GetCurrentAsync(userId, ct);
            if (existing is not null)
                return new QuoteResult(QuoteStatus.AlreadyActive);

            (decimal amount, int days) = plan switch
            {
                PlanType.Individual => (149.00m, 30),
                PlanType.Monthly => (219.00m, 30),
                PlanType.Yearly => (899.00m, 365),
                _ => (0m, 0)
            };

            if (amount <= 0 || days <= 0) return new QuoteResult(QuoteStatus.UnknownPlan);

            var start = DateTime.UtcNow.Date;
            var end = start.AddDays(days);

            _logger.LogInformation("Quote OK user={UserId} plan={Plan} amt={Amount} {Currency} {Start}->{End}",
                userId, plan, amount, "INR", start, end);

            return new QuoteResult(QuoteStatus.Success, new QuoteData(plan, start, end, amount, "INR"));
        }

        public async Task<ConfirmResult> ConfirmAsync(Guid userId, PlanType plan, string paymentReference, bool autoRenew, CancellationToken ct)
        {
            var existing = await GetCurrentAsync(userId, ct);
            if (existing is not null)
                return new ConfirmResult(ConfirmStatus.AlreadyActive);

            if (string.IsNullOrWhiteSpace(paymentReference))
                return new ConfirmResult(ConfirmStatus.PaymentRejected);

            var quote = await QuoteAsync(userId, plan, ct);
            if (quote.Status != QuoteStatus.Success || quote.Data is null)
                return new ConfirmResult(ConfirmStatus.UnknownPlan);

            var sub = new Subscription
            {
                SubscriptionId = Guid.NewGuid(),
                UserId = userId,
                Plan = quote.Data.Plan,
                StartDate = quote.Data.StartDate,
                EndDate = quote.Data.EndDate,
                Status = SubscriptionStatus.Active,
                Amount = quote.Data.Amount,
                Currency = quote.Data.Currency,
                PaymentReference = paymentReference,
                AutoRenew = autoRenew,
                CreatedAt = DateTime.UtcNow
            };

            _db.Subscriptions.Add(sub);
            await _db.SaveChangesAsync(ct);

            // ✅ Attach subscription to user
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct);
            if (user != null)
            {
                user.CurrentSubscriptionId = sub.SubscriptionId;
                user.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }

            _logger.LogInformation("Confirm OK user={UserId} sub={SubId} plan={Plan} amt={Amount} {Currency} autorenew={AutoRenew}",
                userId, sub.SubscriptionId, sub.Plan, sub.Amount, sub.Currency, sub.AutoRenew);

            return new ConfirmResult(ConfirmStatus.Success, sub);
        }
    }
}