using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.AddSecurityName;

public sealed class AddSecurityNameRequestValidator : AbstractValidator<AddSecurityNameRequest>
{
    public AddSecurityNameRequestValidator() => RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
}
