using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>Compares every calculated sale with what the user approved.</summary>
public sealed class SaleReader(AppDbContext dbContext, HoldingReader holdingReader)
{
    /// <summary>Every sale, oldest first. The approvals are tracked, so they can be changed.</summary>
    public async Task<List<ReviewedSale>> GetSalesAsync(CancellationToken cancellationToken) =>
        await ReviewAsync((await holdingReader.CalculateAsync(cancellationToken)).Sales, cancellationToken);

    public async Task<List<ReviewedSale>> ReviewAsync(IReadOnlyList<Sale> sales, CancellationToken cancellationToken)
    {
        var approvals = await dbContext.Set<ApprovedSale>()
            .Include(item => item.AccountTransaction)
            .Include(item => item.CompanyEvent)
            .ToDictionaryAsync(item => (item.AccountId, item.AccountTransactionId, item.CompanyEventId), cancellationToken);

        var reviewed = sales
            .Select(sale => new ReviewedSale(
                sale, approvals.Remove((sale.AccountId, sale.TransactionId, sale.CompanyEventId), out var approval) ? approval : null))
            .ToList();

        // Approved, but no longer a sale: for example a write-off of shares that turn out to be sold before.
        reviewed.AddRange(approvals.Values.Select(item => new ReviewedSale(
            new Sale(
                item.AccountId, item.AccountTransaction?.SecurityId ?? item.CompanyEvent!.SecurityId, item.AccountTransactionId,
                item.CompanyEventId, item.SaleDate, 0, 0, 0, 0, HasWarning: true),
            item)));
        return [.. reviewed.OrderBy(item => item.Sale.Date)];
    }

    public async Task<HashSet<int>> GetLockedYearsAsync(CancellationToken cancellationToken) =>
        await dbContext.Set<YearLock>().Select(item => item.Year).ToHashSetAsync(cancellationToken);
}

public sealed record ReviewedSale(Sale Sale, ApprovedSale? Approval)
{
    public decimal ProfitGbp => Sale.ProceedsGbp - Sale.CostGbp;

    public decimal? ApprovedProfitGbp => Approval?.ProceedsGbp - Approval?.CostGbp;

    public SaleStatus Status
    {
        get
        {
            if (Approval is null)
            {
                return SaleStatus.Suggested;
            }

            var isSame = (Approval.SaleDate, Approval.Quantity, Approval.ProceedsGbp, Approval.CostGbp, Approval.DaysHeld)
                == (Sale.Date, Sale.Quantity, Sale.ProceedsGbp, Sale.CostGbp, Sale.DaysHeld);
            return isSame && !Sale.HasWarning ? SaleStatus.Approved : SaleStatus.NeedsReview;
        }
    }
}

[JsonConverter(typeof(JsonStringEnumConverter<SaleStatus>))]
public enum SaleStatus
{
    Suggested,
    Approved,

    /// <summary>Approved before, but a later change gives other figures.</summary>
    NeedsReview,
}
