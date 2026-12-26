using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.CreateAccount;

public sealed class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(request => request.Code).IsCode();
        RuleFor(request => request.Name).IsName();
        RuleFor(request => request.AccountType).IsInEnum();
        RuleFor(request => request.Note).MaximumLength(500);
    }
}
