// Validators/ConfirmSubscriptionRequestDtoValidator.cs
using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class ConfirmSubscriptionRequestDtoValidator : AbstractValidator<ConfirmSubscriptionRequestDto>
    {
        public ConfirmSubscriptionRequestDtoValidator()
        {
            RuleFor(x => x.Plan)
                .IsInEnum().WithMessage("Invalid plan type.");

            RuleFor(x => x.PaymentReference)
                .NotEmpty().WithMessage("PaymentReference is required.")
                .MaximumLength(100);
        }
    }
}