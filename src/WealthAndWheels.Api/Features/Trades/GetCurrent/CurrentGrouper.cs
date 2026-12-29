using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.GetCurrent;

/// <summary>Values what is held now, and adds it up by company or by account.</summary>
public sealed class CurrentGrouper(
    HoldingNames names, IReadOnlyDictionary<Guid, Security> securities, PriceBook prices, DateTimeOffset now)
{
    private static readonly TimeSpan _oldAge = TimeSpan.FromDays(7);

    public List<CurrentGroupResponse> Group(IEnumerable<Holding> holdings, CurrentGrouping groupBy) =>
    [
        .. holdings.GroupBy(holding => groupBy == CurrentGrouping.Account ? holding.AccountId : holding.SecurityId)
            .Select(group => new CurrentGroupResponse(
                $"{group.Key}",
                groupBy == CurrentGrouping.Account
                    ? $"{names.Accounts[group.Key].Code} · {names.Accounts[group.Key].Name}"
                    : names.Securities[group.Key],
                AddUp([.. group]),
                [
                    .. group.Select(ToResponse)
                        .OrderBy(holding => holding.SecurityName, StringComparer.OrdinalIgnoreCase).ThenBy(holding => holding.AccountCode),
                ]))
            .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase),
    ];

    public CurrentFigures AddUp(IReadOnlyCollection<Holding> holdings)
    {
        var priced = holdings.Select(holding => (Holding: holding, Value: GetValueGbp(holding)))
            .Where(item => item.Value is not null).ToList();
        var (value, profit, total, percent) = Compare(priced);
        return new CurrentFigures(
            holdings.Count, holdings.Count - priced.Count, holdings.Sum(item => item.CostGbp), holdings.Sum(item => item.ChargesGbp),
            holdings.Sum(item => item.IncomeGbp), value, profit, total, percent);
    }

    private static (decimal? Value, decimal? Profit, decimal? Total, decimal? Percent) Compare(List<(Holding Holding, decimal? Value)> items)
    {
        if (items.Count == 0)
        {
            return default;
        }

        var value = items.Sum(item => item.Value);
        var cost = items.Sum(item => item.Holding.CostGbp);
        var total = value - cost + items.Sum(item => item.Holding.IncomeGbp);
        return (value, value - cost, total, cost == 0 ? null : Math.Round(total!.Value / cost * 100, 2));
    }

    private decimal? GetValueGbp(Holding holding) =>
        prices.Prices.TryGetValue(holding.SecurityId, out var price) ? prices.GetValueGbp(holding.Quantity, price.Price, price.Currency) : null;

    private CurrentHoldingResponse ToResponse(Holding holding)
    {
        var security = securities[holding.SecurityId];
        return new CurrentHoldingResponse(
            holding.AccountId,
            names.Accounts[holding.AccountId].Code,
            security.Id,
            security.Name,
            security.Ticker,
            security.QuoteCurrency,
            holding.Quantity,
            holding.OpenedDate,
            DateOnly.FromDateTime(now.UtcDateTime).DayNumber - holding.OpenedDate.DayNumber,
            prices.Prices.TryGetValue(holding.SecurityId, out var price)
                ? new CurrentPriceResponse(price.Price, price.Currency, price.QuotedAt, price.Source, now - price.QuotedAt > _oldAge)
                : null,
            AddUp([holding]),
            [.. holding.Lines.OrderBy(line => line.Date).Select(line => HoldingLineResponse.From(line, names))]);
    }
}
