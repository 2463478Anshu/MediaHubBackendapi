using System.Security.Claims;
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubscriptionController : ControllerBase
    {
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly IAuthRepository _authRepository;

        private static readonly Dictionary<PlanType, (decimal Price, string BillingLabel, int Days, string Description)> PlanConfig =
            new()
            {
                { PlanType.Individual, (149.00m, "Prepaid or monthly", 30, "Perfect for one account. Watch and listen without ads, online or offline.") },
                { PlanType.Monthly,    (219.00m, "Monthly",           30, "Monthly verification required. Free trial for eligible new members only.") },
                { PlanType.Yearly,     (899.00m, "Yearly",           365, "Annual verification required. Free trial for eligible new members only.") }
            };

        public SubscriptionController(
            ISubscriptionRepository subscriptionRepository,
            IAuthRepository authRepository)
        {
            _subscriptionRepository = subscriptionRepository;
            _authRepository = authRepository;
        }

        private Guid? GetCurrentUserId()
        {
            var id =
                User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                User.FindFirstValue("sub") ??
                User.FindFirstValue("userId");

            return Guid.TryParse(id, out var guid) ? guid : null;
        }

        [AllowAnonymous]
        [HttpGet("plans")]
        public IActionResult GetPlans()
        {
            var plans = PlanConfig.Select(kvp => new PlanDto
            {
                Title = kvp.Key.ToString(),
                BillingLabel = kvp.Value.BillingLabel,
                Description = kvp.Value.Description,
                Price = kvp.Value.Price,
                Currency = "INR",
                DurationDays = kvp.Value.Days
            });

            return Ok(plans);
        }

        // -------- Get the user's current active subscription --------
        [AllowAnonymous]
        [HttpGet("me/current")]
        public async Task<IActionResult> GetMyCurrent(CancellationToken ct)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized("Invalid token (no user id).");

            var current = await _subscriptionRepository.GetActiveByUserIdAsync(userId.Value, ct);
            if (current is null) return Ok(null);

            var now = DateTime.UtcNow; // <-- add this
            var isActive = current.Status == SubscriptionStatus.Active && current.EndDate >= now;

            return Ok(new
            {
                subscriptionId = current.SubscriptionId,
                plan = current.Plan.ToString(),
                status = current.Status.ToString(),
                startDate = current.StartDate,
                endDate = current.EndDate,
                amount = current.Amount,
                currency = current.Currency,
                paymentReference = current.PaymentReference,
                autoRenew = current.AutoRenew,
                active = isActive // <-- added boolean for Fix B
            });
        }

        // -------- Get the user's subscription history --------
        [AllowAnonymous]
        [HttpGet("me/history")]
        public async Task<IActionResult> GetMyHistory(CancellationToken ct)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized("Invalid token (no user id).");

            var list = await _subscriptionRepository.GetByUserIdAsync(userId.Value, ct);

            var dto = list.Select(s => new SubscriptionDto
            {
                SubscriptionId = s.SubscriptionId,
                Plan = s.Plan.ToString(),
                Status = s.Status.ToString(),
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                Amount = s.Amount,
                Currency = s.Currency,
                PaymentReference = s.PaymentReference,
                AutoRenew = s.AutoRenew // ✅ include it
            });

            return Ok(dto);
        }

        // -------- Quote --------
        [AllowAnonymous]
        [HttpPost("quote")]
        public async Task<IActionResult> Quote([FromBody] QuoteSubscriptionRequestDto req, CancellationToken ct)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized("Invalid token (no user id).");

            var existingActive = await _subscriptionRepository.GetActiveByUserIdAsync(userId.Value, ct);
            if (existingActive != null)
            {
                return BadRequest(new
                {
                    message = $"You already have an active {existingActive.Plan} plan until {existingActive.EndDate:yyyy-MM-dd}."
                });
            }

            if (!PlanConfig.TryGetValue(req.Plan, out var config))
                return BadRequest("Unknown plan.");

            var nowUtc = DateTime.UtcNow;
            var end = nowUtc.AddDays(config.Days);

            var quote = new SubscriptionQuoteDto
            {
                Plan = req.Plan.ToString(),
                StartDate = nowUtc,
                EndDate = end,
                Amount = config.Price,
                Currency = "INR"
            };

            return Ok(quote);
        }

        // -------- Confirm --------
        [AllowAnonymous]
        [HttpPost("confirm")]
        public async Task<IActionResult> Confirm([FromBody] CreateSubscriptionRequestDto req, CancellationToken ct)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized("Invalid token (no user id).");

            var existingActive = await _subscriptionRepository.GetActiveByUserIdAsync(userId.Value, ct);
            if (existingActive != null)
            {
                return BadRequest(new
                {
                    message = $"You already have an active {existingActive.Plan} plan until {existingActive.EndDate:yyyy-MM-dd}."
                });
            }

            if (!PlanConfig.TryGetValue(req.Plan, out var config))
                return BadRequest("Unknown plan.");

            var start = DateTime.UtcNow;
            var end = start.AddDays(config.Days);

            var entity = new Subscription
            {
                SubscriptionId = Guid.NewGuid(),
                UserId = userId.Value,
                Plan = req.Plan,
                Status = SubscriptionStatus.Active,
                StartDate = start,
                EndDate = end,
                Amount = config.Price,
                Currency = "INR",
                PaymentReference = req.PaymentReference,
                AutoRenew = req.AutoRenew, // ✅ persist user's choice
                CreatedAt = DateTime.UtcNow
            };

            await _subscriptionRepository.AddAsync(entity, ct);

            var user = await _authRepository.GetByIdAsync(userId.Value);
            if (user is not null)
            {
                user.CurrentSubscriptionId = entity.SubscriptionId;
                user.UpdatedAt = DateTime.UtcNow;
                await _authRepository.UpdateAsync(user);
            }

            var dto = new SubscriptionDto
            {
                SubscriptionId = entity.SubscriptionId,
                Plan = entity.Plan.ToString(),
                Status = entity.Status.ToString(),
                StartDate = entity.StartDate,
                EndDate = entity.EndDate,
                Amount = entity.Amount,
                Currency = entity.Currency,
                PaymentReference = entity.PaymentReference,
                AutoRenew = entity.AutoRenew // ✅ include it in response
            };

            return Ok(dto);
        }
    }
}