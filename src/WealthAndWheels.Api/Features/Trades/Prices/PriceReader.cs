using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>Loads the saved prices with the latest exchange rates. Doesn't ask the price provider.</summary>
public sealed class PriceReader(AppDbContext dbContext)
{
    public async Task<PriceBook> GetAsync(CancellationToken cancellationToken) => new(
        await dbContext.Set<SecurityPrice>().AsNoTracking().ToDictionaryAsync(price => price.SecurityId, cancellationToken),
        await dbContext.Set<FxRate>().AsNoTracking()
            .GroupBy(rate => rate.Currency)
            .Select(group => group.OrderByDescending(rate => rate.RateDate).First())
            .ToDictionaryAsync(rate => rate.Currency, rate => rate.RateToGbp, cancellationToken));
}

public sealed record PriceBook(IReadOnlyDictionary<Guid, SecurityPrice> Prices, IReadOnlyDictionary<string, decimal> RatesToGbp)
{
    /// <summary>At the last known price. Null when there is no price or no exchange rate.</summary>
    public decimal? GetValueGbp(Guid securityId, decimal quantity) =>
        Prices.TryGetValue(securityId, out var price) ? GetValueGbp(quantity, price.Price, price.Currency) : null;

    /// <summary>In whole pennies, so the values on the screen add up. Null when there is no exchange rate.</summary>
    public decimal? GetValueGbp(decimal quantity, decimal price, string currency) =>
        currency == "GBP" ? Math.Round(quantity * price, 2)
        : RatesToGbp.TryGetValue(currency, out var rate) ? Math.Round(quantity * price * rate, 2)
        : null;
}
