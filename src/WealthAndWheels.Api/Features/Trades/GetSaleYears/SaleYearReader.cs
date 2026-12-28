using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetSaleYears;

/// <summary>Adds up the sales of each year, and decides if the year can be locked.</summary>
public sealed class SaleYearReader(AppDbContext dbContext, SaleReader reader, HoldingReader holdingReader)
{
    /// <summary>Newest first.</summary>
    public async Task<List<SaleYearResponse>> GetYearsAsync(CancellationToken cancellationToken)
    {
        var sales = await reader.GetSalesAsync(cancellationToken);
        var lockedYears = await reader.GetLockedYearsAsync(cancellationToken);

        // Accounts with only manual entries have no imports, so nothing can be missing there.
        var imports = await dbContext.Set<ImportBatch>()
            .GroupBy(batch => new { batch.AccountId, batch.FileKind })
            .Select(group => new { group.Key.AccountId, EndDate = group.Max(batch => batch.PeriodEndDate) })
            .Join(dbContext.Set<Account>(), import => import.AccountId, account => account.Id, (import, account) => new { account.Code, import.EndDate })
            .OrderBy(import => import.Code)
            .ToListAsync(cancellationToken);

        var openPayments = (await holdingReader.CalculateAsync(null, cancellationToken)).Now.Where(holding => holding.OpenPayment is not null).ToList();
        var names = await holdingReader.GetNamesAsync(cancellationToken);

        return [.. sales
            .GroupBy(item => item.Sale.Date.Year)
            .OrderByDescending(group => group.Key)
            .Select(group => new SaleYearResponse(
                group.Key,
                group.Count(),
                group.Count(item => item.Status == SaleStatus.Approved),
                group.Count(item => item.Status == SaleStatus.NeedsReview),
                // A locked year keeps its approved total, whatever is imported later.
                group.Sum(item => lockedYears.Contains(group.Key) ? item.ApprovedProfitGbp ?? 0 : item.ProfitGbp),
                lockedYears.Contains(group.Key),
                GetLockProblem(group.Key, group)))];

        string? GetLockProblem(int year, IEnumerable<ReviewedSale> yearSales)
        {
            var lastDay = new DateOnly(year, 12, 31);
            return DateTimeOffset.UtcNow.Year <= year ? $"{year} isn't over yet."
                : yearSales.Any(item => item.Status != SaleStatus.Approved) ? "Approve every sale first."
                : openPayments.Find(holding => holding.OpenPayment!.Date <= lastDay) is { } unpaid
                    ? $"Add the company event for the {names.Securities[unpaid.SecurityId]} payment first."
                : imports.Find(import => import.EndDate <= lastDay) is { } import ? $"Import {import.Code} past 31 December {year} first."
                : null;
        }
    }
}

/// <summary>The lock problem says why the year can't be locked yet. Null means it can.</summary>
public sealed record SaleYearResponse(
    int Year, int SaleCount, int ApprovedCount, int NeedsReviewCount, decimal ProfitGbp, bool IsLocked, string? LockProblem);
