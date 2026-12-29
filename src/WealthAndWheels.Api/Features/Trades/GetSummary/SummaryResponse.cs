namespace WealthAndWheels.Api.Features.Trades.GetSummary;

/// <summary>What the accounts are worth, and where the return came from. There are only a few accounts and years, so no pages.</summary>
/// <param name="Total">All accounts together.</param>
/// <param name="Accounts">In order of code.</param>
/// <param name="YearsTotal">All years together. The unrealised profit isn't in it.</param>
/// <param name="Years">Newest first.</param>
/// <param name="UnrealisedGbp">The profit on the shares that are still held. It is only known for today, so it has no year.</param>
/// <param name="UnpricedCount">Companies without a price. Their shares count at what they cost.</param>
/// <param name="WarningCount">Holdings with a warning on the Company events screen, so the figures may be wrong.</param>
public sealed record SummaryResponse(
    AccountFigures Total,
    IReadOnlyList<AccountSummaryResponse> Accounts,
    YearFigures YearsTotal,
    IReadOnlyList<YearSummaryResponse> Years,
    decimal UnrealisedGbp,
    int UnpricedCount,
    int WarningCount);

public sealed record AccountSummaryResponse(string Code, string Name, AccountFigures Figures);

public sealed record YearSummaryResponse(int Year, YearFigures Figures);

/// <summary>
/// The worth is the shares and the cash. The return is everything the account earned: the total of its years and the unrealised
/// profit. So the worth is what was paid in, plus what was taken out (a negative amount), plus the return. The percent compares
/// the return with everything that was paid in, and is null when that is nothing.
/// </summary>
public sealed record AccountFigures(
    decimal SharesGbp,
    decimal CashGbp,
    decimal WorthGbp,
    decimal PaidInGbp,
    decimal TakenOutGbp,
    decimal ReturnGbp,
    decimal? ReturnPercent);

/// <summary>
/// Money that left the account is negative. The total is the sale profit, dividends, bonuses, interest and account fees (with
/// taxes). The charges are those of the trades, for information: the sale profit and the unrealised profit include them.
/// </summary>
public sealed record YearFigures(
    decimal PaidInGbp,
    decimal TakenOutGbp,
    decimal SaleProfitGbp,
    decimal DividendsGbp,
    decimal BonusesGbp,
    decimal InterestGbp,
    decimal AccountFeesGbp,
    decimal TotalGbp,
    decimal ChargesGbp)
{
    /// <summary>An estimate of the currency charges inside exchange rates. Not in the charges, but the profits include it.</summary>
    public decimal HiddenChargesGbp { get; init; }
}
