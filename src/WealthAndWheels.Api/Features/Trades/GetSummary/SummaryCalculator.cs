using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.GetSummary;

/// <summary>
/// Adds up everything that happened in the accounts. Every amount counts in the year of its own date, so a dividend can be in
/// another year than on History. All sales count, approved or not, because their money is in the account.
/// </summary>
public static class SummaryCalculator
{
    public static SummaryResponse Calculate(
        IReadOnlyList<Account> accounts,
        IReadOnlyList<CashTotal> cash,
        IReadOnlyList<Sale> sales,
        IReadOnlyList<Holding> holdings,
        PriceBook prices)
    {
        var shares = holdings.Where(holding => holding.Quantity > 0)
            .Select(holding => new ValuedShares(holding, prices.GetValueGbp(holding.SecurityId, holding.Quantity)))
            .ToList();
        // Every trade is in here once: the parts of a sale and of what is left add up to the whole trade.
        var lines = sales.SelectMany(sale => sale.Lines).Concat(holdings.SelectMany(holding => holding.Lines)).ToList();

        return new SummaryResponse(
            GetAccountFigures(cash, sales, shares),
            [
                .. accounts.Select(account => new AccountSummaryResponse(account.Code, account.Name, GetAccountFigures(
                    [.. cash.Where(item => item.AccountId == account.Id)],
                    [.. sales.Where(sale => sale.AccountId == account.Id)],
                    [.. shares.Where(item => item.Holding.AccountId == account.Id)]))),
            ],
            GetYearFigures(cash, sales, lines),
            [
                .. cash.Select(item => item.Year).Union(sales.Select(sale => sale.Date.Year)).OrderDescending()
                    .Select(year => new YearSummaryResponse(year, GetYearFigures(
                        [.. cash.Where(item => item.Year == year)],
                        [.. sales.Where(sale => sale.Date.Year == year)],
                        [.. lines.Where(line => line.Date.Year == year)]))),
            ],
            shares.Sum(item => item.ProfitGbp),
            shares.Where(item => item.ValueGbp is null).DistinctBy(item => item.Holding.SecurityId).Count(),
            holdings.Count(holding => holding.HasWarning));
    }

    private static AccountFigures GetAccountFigures(
        IReadOnlyList<CashTotal> cash, IReadOnlyList<Sale> sales, IReadOnlyList<ValuedShares> shares)
    {
        var years = GetYearFigures(cash, sales, []);
        var sharesGbp = shares.Sum(item => item.Holding.CostGbp + item.ProfitGbp);
        var cashGbp = cash.Sum(item => item.AmountGbp);
        var returnGbp = years.TotalGbp + shares.Sum(item => item.ProfitGbp);
        return new AccountFigures(
            sharesGbp, cashGbp, sharesGbp + cashGbp, years.PaidInGbp, years.TakenOutGbp, returnGbp,
            years.PaidInGbp == 0 ? null : Math.Round(returnGbp / years.PaidInGbp * 100, 2));
    }

    private static YearFigures GetYearFigures(IReadOnlyList<CashTotal> cash, IReadOnlyList<Sale> sales, IReadOnlyList<HoldingLine> lines)
    {
        var saleProfit = sales.Sum(sale => sale.ProceedsGbp - sale.CostGbp);
        var dividends = Sum(TransactionType.Dividend);
        var bonuses = Sum(TransactionType.Bonus);
        var interest = Sum(TransactionType.Interest);
        var fees = Sum(TransactionType.Fee) + Sum(TransactionType.Tax);
        return new YearFigures(
            Sum(TransactionType.Deposit), Sum(TransactionType.Withdrawal), saleProfit, dividends, bonuses, interest, fees,
            saleProfit + dividends + bonuses + interest + fees, lines.Sum(line => line.ChargesGbp))
        {
            HiddenChargesGbp = lines.Sum(line => line.Estimate?.HiddenChargesGbp ?? 0),
        };

        decimal Sum(TransactionType type) => cash.Where(item => item.Type == type).Sum(item => item.AmountGbp);
    }

    private sealed record ValuedShares(Holding Holding, decimal? ValueGbp)
    {
        /// <summary>Without a price nothing is known, so the shares count at what they cost.</summary>
        public decimal ProfitGbp => (ValueGbp ?? Holding.CostGbp) - Holding.CostGbp;
    }
}

/// <summary>All transactions of one type, in one account and year.</summary>
public sealed record CashTotal(Guid AccountId, int Year, TransactionType Type, decimal AmountGbp);
