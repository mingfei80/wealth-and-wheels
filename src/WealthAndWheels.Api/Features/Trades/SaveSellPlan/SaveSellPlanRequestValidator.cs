using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.SaveSellPlan;

public sealed class SaveSellPlanRequestValidator : AbstractValidator<SaveSellPlanRequest>
{
    public SaveSellPlanRequestValidator()
    {
        RuleFor(request => request.Currency).NotEmpty().Matches("^[A-Z]{3}$");
        RuleFor(request => request.TargetPrice).GreaterThan(0).PrecisionScale(28, 10, true);
    }
}
