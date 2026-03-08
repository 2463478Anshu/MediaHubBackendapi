// Validators/SubscriptionModelValidator.cs
using DigContMngtAndSubsPtfrmApi.Models;
using FluentValidation;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class SubscriptionModelValidator : AbstractValidator<Subscription>
    {
        public SubscriptionModelValidator()
        {
            RuleFor(x => x.EndDate)
                .GreaterThan(x => x.StartDate)
                .WithMessage("EndDate must be greater than StartDate.");

            RuleFor(x => x.Amount)
                .GreaterThan(0m).WithMessage("Amount must be greater than zero.");

            RuleFor(x => x.Currency)
                .Must(c => new[] { "INR", "USD", "EUR" }.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Currency must be INR, USD, or EUR.");
        }
    }
}