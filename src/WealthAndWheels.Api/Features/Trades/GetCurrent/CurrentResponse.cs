using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetCurrent;

/// <summary>One page of groups, and the total of all pages.</summary>
/// <param name="Groups">The companies or the accounts.</param>
/// <param name="Total">All pages together.</param>
/// <param name="WarningCount">Holdings with a warning on the Company events screen, so their figures may be wrong.</param>
public sealed record CurrentResponse(PagedList<CurrentGroupResponse> Groups, CurrentFigures Total, int WarningCount);

/// <param name="Key">The ID of the company or the account.</param>
/// <param name="Name">The name of the company, or the code and name of the account.</param>
/// <param name="Figures">All holdings together.</param>
/// <param name="ShareFigures">Null for an account, because its shares can have several currencies.</param>
/// <param name="Holdings">In order of company and account.</param>
public sealed record CurrentGroupResponse(
    string Key, string Name, CurrentFigures Figures, ShareFigures? ShareFigures, IReadOnlyList<CurrentHoldingResponse> Holdings);

/// <summary>
/// The value is what the shares are worth now. The profit is the value minus the cost, and the total adds the income. These are
/// null without a price, and then they only count the holdings that have one. The plan figures are the total when the shares are
/// sold at the planned price. The charges are for information: the cost includes them.
/// </summary>
public sealed record CurrentFigures(
    int HoldingCount,
    int UnpricedCount,
    decimal CostGbp,
    decimal ChargesGbp,
    decimal IncomeGbp,
    decimal? ValueGbp,
    decimal? ProfitGbp,
    decimal? TotalGbp,
    decimal? TotalPercent,
    decimal? PlanTotalGbp,
    decimal? PlanPercent)
{
    /// <summary>An estimate of the currency charges inside exchange rates. Not in the charges, but the cost includes it.</summary>
    public decimal HiddenChargesGbp { get; init; }
}

/// <summary>
/// One company in the currency of its shares, to compare with a broker that shows the same. The profit is the value minus the
/// cost, so it leaves out the income and, for foreign shares, the exchange rate and the charges. A figure is null when a price
/// that it needs isn't known in this currency.
/// </summary>
public sealed record ShareFigures(string Currency, ShareCost? Cost, decimal? Value, decimal? Profit, decimal? Percent);

/// <summary>The shares of one company in one account.</summary>
public sealed record CurrentHoldingResponse(
    Guid AccountId,
    string AccountCode,
    Guid SecurityId,
    string SecurityName,
    string? Ticker,
    string QuoteCurrency,
    decimal Quantity,
    DateOnly OpenedDate,
    int DaysHeld,
    CurrentPriceResponse? Price,
    SellPlanResponse? Plan,
    CurrentFigures Figures,
    ShareFigures ShareFigures,
    IReadOnlyList<HoldingLineResponse> Lines,
    IReadOnlyList<HoldingReminderResponse> Reminders);

/// <summary>A reminder about the company that is still to do.</summary>
public sealed record HoldingReminderResponse(string Text, DateOnly? DueDate, ReminderPlan? Plan);

/// <summary>Old means that the price is more than a week old.</summary>
public sealed record CurrentPriceResponse(decimal Price, string Currency, DateTimeOffset QuotedAt, PriceSource Source, bool IsOld);

public sealed record SellPlanResponse(decimal TargetPrice, string Currency);
