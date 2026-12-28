using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.ApproveSales;

/// <summary>Approves sales, oldest first. Changes the context, but the caller saves.</summary>
public sealed class SaleApprover(AppDbContext dbContext, SaleReader reader)
{
    /// <summary>Approves the chosen sales that aren't approved yet.</summary>
    /// <returns>How many were approved, and why each of the others was not.</returns>
    public async Task<(int Approved, List<string> Problems)> ApproveAsync(Func<Sale, bool> isChosen, CancellationToken cancellationToken)
    {
        var lockedYears = await reader.GetLockedYearsAsync(cancellationToken);
        var mergers = new Queue<CompanyEvent>(await dbContext.Set<CompanyEvent>().AsNoTracking()
            .Where(item => item.Type == CompanyEventType.Merger)
            .OrderBy(item => item.EffectiveDate)
            .ToListAsync(cancellationToken));
        var waiting = new HashSet<(Guid AccountId, Guid SecurityId)>();
        var approved = 0;
        var problems = new List<string>();
        foreach (var item in (await reader.GetSalesAsync(cancellationToken)).Where(item => item.Status != SaleStatus.Approved))
        {
            var sale = item.Sale;

            // After a merger, the sales of the new company wait for those of the old one.
            while (mergers.TryPeek(out var merger) && merger.EffectiveDate <= sale.Date)
            {
                mergers.Dequeue();
                waiting.UnionWith([.. waiting.Where(key => key.SecurityId == merger.SecurityId).Select(key => (key.AccountId, merger.NewSecurityId!.Value))]);
            }

            var problem = !isChosen(sale) ? string.Empty
                : sale.HasWarning ? "This sale doesn't add up. Check the warnings on the Company events screen first."
                : lockedYears.Contains(sale.Date.Year) ? $"{sale.Date.Year} is locked."
                : waiting.Contains((sale.AccountId, sale.SecurityId)) ? "Approve the older sales of this holding first."
                : null;
            if (problem is null)
            {
                Approve(item);
                approved++;
                continue;
            }

            // The cost of a later sale depends on this one.
            waiting.Add((sale.AccountId, sale.SecurityId));
            if (problem.Length > 0)
            {
                problems.Add(problem);
            }
        }

        return (approved, problems);
    }

    private void Approve(ReviewedSale item)
    {
        var approval = item.Approval ?? new ApprovedSale
        {
            AccountId = item.Sale.AccountId,
            AccountTransactionId = item.Sale.TransactionId,
            CompanyEventId = item.Sale.CompanyEventId,
        };
        approval.SaleDate = item.Sale.Date;
        approval.Quantity = item.Sale.Quantity;
        approval.ProceedsGbp = item.Sale.ProceedsGbp;
        approval.CostGbp = item.Sale.CostGbp;
        approval.DaysHeld = item.Sale.DaysHeld;
        approval.ApprovedAt = DateTimeOffset.UtcNow;
        if (item.Approval is null)
        {
            dbContext.Add(approval);
        }
    }
}
