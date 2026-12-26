using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.UpdateAccount;

public sealed class UpdateAccountRequestValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountRequestValidator()
    {
        RuleFor(request => request.Code).IsCode();
        RuleFor(request => request.Name).IsName();
        RuleFor(request => request.AccountType).IsInEnum();
        RuleFor(request => request.Note).MaximumLength(500);
    }
}
