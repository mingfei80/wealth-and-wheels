using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.CreateSecurity;

public sealed class CreateSecurityRequestValidator : AbstractValidator<CreateSecurityRequest>
{
    public CreateSecurityRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.QuoteCurrency).NotEmpty().Matches("^[A-Z]{3}$").WithMessage("Use a currency code, such as GBP.");
        RuleFor(request => request.Ticker).MaximumLength(20);
        RuleFor(request => request.Isin).Matches("^[A-Za-z]{2}[A-Za-z0-9]{9}[0-9]$")
            .WithMessage("An ISIN has 12 characters: 2 letters, 9 letters or digits, and a digit.");
    }
}
