// Validators/QuoteSubscriptionRequestDtoValidator.cs
using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class QuoteSubscriptionRequestDtoValidator : AbstractValidator<QuoteSubscriptionRequestDto>
    {
        public QuoteSubscriptionRequestDtoValidator()
        {
            RuleFor(x => x.Plan)
                .IsInEnum()
                .WithMessage("Invalid plan type.");
        }
    }
}