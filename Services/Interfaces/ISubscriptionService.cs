// Services/Interfaces/ISubscriptionService.cs
using DigContMngtAndSubsPtfrmApi.Models;

namespace DigContMngtAndSubsPtfrmApi.Services.Interfaces
{
    public enum QuoteStatus { Success, AlreadyActive, UnknownPlan }
    public record QuoteData(PlanType Plan, DateTime StartDate, DateTime EndDate, decimal Amount, string Currency);
    public record QuoteResult(QuoteStatus Status, QuoteData? Data = null);

    public enum ConfirmStatus { Success, AlreadyActive, UnknownPlan, PaymentRejected }
    public record ConfirmResult(ConfirmStatus Status, Subscription? Created = null);

    public interface ISubscriptionService
    {
        Task<Subscription?> GetCurrentAsync(Guid userId, CancellationToken ct);
        Task<QuoteResult> QuoteAsync(Guid userId, PlanType plan, CancellationToken ct);
        Task<ConfirmResult> ConfirmAsync(Guid userId, PlanType plan, string paymentReference, bool autoRenew, CancellationToken ct);
    }
}