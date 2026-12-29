using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.SavePrices;

public sealed class SavePricesRequestValidator : AbstractValidator<SavePricesRequest>
{
    public SavePricesRequestValidator()
    {
        RuleFor(request => request.Prices).NotEmpty()
            .Must(prices => prices.DistinctBy(price => price.SecurityId).Count() == prices.Count).WithMessage("A company is in the list twice.");
        RuleForEach(request => request.Prices).ChildRules(price =>
        {
            price.RuleFor(item => item).Must(item => item.Ticker is null != item.Price is null)
                .WithMessage("Give either a ticker or a price.");
            price.RuleFor(item => item.Ticker).Matches("^[A-Za-z0-9.&-]{1,20}$").WithMessage("Use a ticker, such as ABC.L.");
            price.RuleFor(item => item.Price).GreaterThan(0).PrecisionScale(28, 10, true);
            price.RuleFor(item => item.Currency).NotEmpty().Matches("^[A-Z]{3}$").When(item => item.Price is not null);
        });
    }
}
