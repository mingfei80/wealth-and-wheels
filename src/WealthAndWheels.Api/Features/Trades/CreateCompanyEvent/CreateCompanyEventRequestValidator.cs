using FluentValidation;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateCompanyEvent;

public sealed class CreateCompanyEventRequestValidator : AbstractValidator<CreateCompanyEventRequest>
{
    public CreateCompanyEventRequestValidator()
    {
        RuleFor(request => request.Type).IsInEnum();
        RuleFor(request => request.EffectiveDate).IsPastDate();
        RuleFor(request => request.SharesBefore).GreaterThan(0).PrecisionScale(28, 10, true);
        RuleFor(request => request.SharesAfter).GreaterThan(0).PrecisionScale(28, 10, true);
        RuleFor(request => request.Quantity).GreaterThan(0).PrecisionScale(28, 10, true);
        RuleFor(request => request.Note).MaximumLength(500);

        When(request => request.Type is CompanyEventType.Split or CompanyEventType.Merger, () =>
        {
            RuleFor(request => request.SharesBefore).NotNull();
            RuleFor(request => request.SharesAfter).NotNull();
        });
        RuleFor(request => request.NewSecurityId)
            .NotNull().WithMessage("Choose the new company.")
            .NotEqual(request => request.SecurityId).WithMessage("Choose another company.")
            .When(request => request.Type == CompanyEventType.Merger);
        RuleFor(request => request.CashAccountTransactionId).NotNull().WithMessage("Choose the payment.")
            .When(request => request.Type == CompanyEventType.Buyout);
    }
}
