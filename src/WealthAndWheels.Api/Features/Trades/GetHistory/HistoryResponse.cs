using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetHistory;

/// <summary>One page of groups, and the total of all pages. The last two say what isn't in any figure yet.</summary>
/// <param name="Groups">The years or the companies.</param>
/// <param name="Total">All pages together.</param>
/// <param name="WaitingCount">The sales that aren't approved.</param>
/// <param name="HeldIncomeGbp">Income on shares that are still held, of all years. It counts when the shares are sold.</param>
public sealed record HistoryResponse(PagedList<HistoryGroupResponse> Groups, HistoryFigures Total, int WaitingCount, decimal HeldIncomeGbp);

/// <param name="Key">The year, or the ID of the company.</param>
/// <param name="Name">The year, or the name of the company.</param>
/// <param name="Figures">The sales and the other income together.</param>
/// <param name="Sales">Newest first.</param>
/// <param name="OtherIncome">Paid in a later year than the last sale, so it counts in the year it was paid.</param>
public sealed record HistoryGroupResponse(
    string Key,
    string Name,
    HistoryFigures Figures,
    IReadOnlyList<HistorySaleResponse> Sales,
    IReadOnlyList<HistoryIncomeResponse> OtherIncome);

/// <summary>
/// The total is the sale profit and the income: the dividends and bonuses on the sold shares. The percent compares it with
/// the cost, and is null when they cost nothing. The charges are for information: the cost and the proceeds include them.
/// </summary>
public sealed record HistoryFigures(
    int SaleCount,
    decimal CostGbp,
    decimal ProceedsGbp,
    decimal ChargesGbp,
    decimal ProfitGbp,
    decimal IncomeGbp,
    decimal TotalGbp,
    decimal? TotalPercent);

/// <summary>
/// The cost and the proceeds are the approved ones. When the sale needs a review, its lines show what the calculation gives now.
/// </summary>
public sealed record HistorySaleResponse(
    Guid Id,
    DateOnly SaleDate,
    string AccountCode,
    string SecurityName,
    bool IsCompanyEvent,
    decimal Quantity,
    int DaysHeld,
    SaleStatus Status,
    HistoryFigures Figures,
    IReadOnlyList<HistoryLineResponse> Lines);

public sealed record HistoryIncomeResponse(string AccountCode, HistoryLineResponse Line);

/// <summary>The quantity, amount and charges of the sold shares only. See <see cref="HoldingLine"/> for the full ones.</summary>
public sealed record HistoryLineResponse(
    HoldingLineType Type,
    DateOnly Date,
    string SecurityName,
    decimal? Quantity,
    decimal? FullQuantity,
    decimal? UnitPrice,
    string? PriceCurrency,
    decimal AmountGbp,
    decimal? FullAmountGbp,
    decimal ChargesGbp);
