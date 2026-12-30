using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.GetCurrent;

/// <summary>Values what is held now, and adds it up by company or by account.</summary>
public sealed class CurrentGrouper(
    HoldingNames names,
    IReadOnlyDictionary<Guid, Security> securities,
    PriceBook prices,
    IReadOnlyList<SellPlan> plans,
    IReadOnlyList<Reminder> reminders,
    DateTimeOffset now)
{
    private static readonly TimeSpan _oldAge = TimeSpan.FromDays(7);

    private readonly Dictionary<(Guid AccountId, Guid SecurityId), SellPlan> _plans =
        plans.ToDictionary(plan => (plan.AccountId, plan.SecurityId));

    public List<CurrentGroupResponse> Group(IEnumerable<Holding> holdings, CurrentGrouping groupBy) =>
    [
        .. holdings.GroupBy(holding => groupBy == CurrentGrouping.Account ? holding.AccountId : holding.SecurityId)
            .Select(group => new CurrentGroupResponse(
                $"{group.Key}",
                groupBy == CurrentGrouping.Account
                    ? $"{names.Accounts[group.Key].Code} · {names.Accounts[group.Key].Name}"
                    : names.Securities[group.Key],
                AddUp([.. group]),
                groupBy == CurrentGrouping.Company ? GetShareFigures([.. group]) : null,
                [
                    .. group.Select(ToResponse)
                        .OrderBy(holding => holding.SecurityName, StringComparer.OrdinalIgnoreCase).ThenBy(holding => holding.AccountCode),
                ]))
            .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase),
    ];

    public CurrentFigures AddUp(IReadOnlyCollection<Holding> holdings)
    {
        var priced = holdings.Select(holding => (Holding: holding, Value: prices.GetValueGbp(holding.SecurityId, holding.Quantity)))
            .Where(item => item.Value is not null).ToList();
        var planned = holdings.Select(holding => (Holding: holding, Value: GetPlanValueGbp(holding)))
            .Where(item => item.Value is not null).ToList();
        var (value, profit, total, percent) = Compare(priced);
        var (_, _, planTotal, planPercent) = Compare(planned);
        return new CurrentFigures(
            holdings.Count, holdings.Count - priced.Count, holdings.Sum(item => item.CostGbp), holdings.Sum(item => item.ChargesGbp),
            holdings.Sum(item => item.IncomeGbp), value, profit, total, percent, planTotal, planPercent)
        {
            HiddenChargesGbp = holdings.Sum(item => item.HiddenChargesGbp),
        };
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
        return (value, value - cost, total, GetPercent(total, cost));
    }

    private static decimal? GetPercent(decimal? result, decimal? cost) =>
        result is { } amount && cost is { } paid and not 0 ? Math.Round(amount / paid * 100, 2) : null;

    /// <summary>For holdings of one company.</summary>
    private ShareFigures GetShareFigures(IReadOnlyCollection<Holding> holdings)
    {
        var id = holdings.First().SecurityId;
        var price = prices.Prices.GetValueOrDefault(id);
        var currency = price?.Currency ?? securities[id].QuoteCurrency;
        var buys = holdings.SelectMany(holding => holding.Lines).Where(line => line.Type == HoldingLineType.Buy)
            .Select(line => line.GetShareCost(currency)).ToList();
        var cost = currency == "GBP" ? new ShareCost(holdings.Sum(holding => holding.CostGbp), false)
            : buys.Contains(null) ? null
            : new ShareCost(buys.Sum(buy => buy!.Amount), buys.Exists(buy => buy!.IsEstimated));
        decimal? value = price is null ? null : holdings.Sum(holding => Math.Round(holding.Quantity * price.Price, 2));
        var profit = value - cost?.Amount;
        return new ShareFigures(currency, cost, value, profit, GetPercent(profit, cost?.Amount));
    }

    private decimal? GetPlanValueGbp(Holding holding) =>
        GetPlan(holding) is { } plan ? prices.GetValueGbp(holding.Quantity, plan.TargetPrice, plan.Currency) : null;

    private SellPlan? GetPlan(Holding holding) => _plans.GetValueOrDefault((holding.AccountId, holding.SecurityId));

    private CurrentHoldingResponse ToResponse(Holding holding)
    {
        var plan = GetPlan(holding);
        var security = securities[holding.SecurityId];
        var shareFigures = GetShareFigures([holding]);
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
            plan is null ? null : new SellPlanResponse(plan.TargetPrice, plan.Currency),
            AddUp([holding]),
            shareFigures,
            [
                .. holding.Lines.OrderBy(line => line.Date)
                    .Select(line => HoldingLineResponse.From(line, names) with { ShareCost = line.GetShareCost(shareFigures.Currency) }),
            ],
            [
                .. reminders.Where(reminder => reminder.SecurityId == security.Id)
                    .OrderBy(reminder => reminder.DueDate ?? DateOnly.MaxValue)
                    .Select(reminder => new HoldingReminderResponse(reminder.Text, reminder.DueDate, reminder.Plan)),
            ]);
    }
}
