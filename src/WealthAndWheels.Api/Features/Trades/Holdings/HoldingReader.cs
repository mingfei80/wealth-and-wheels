using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>Loads what the <see cref="HoldingCalculator"/> needs, and the names to show with the result.</summary>
public sealed class HoldingReader(AppDbContext dbContext)
{
    /// <param name="extra">An event that isn't saved yet, to see its effect.</param>
    /// <param name="cancellationToken">Stops the queries.</param>
    /// <returns>The holdings now, and with the extra event.</returns>
    public async Task<(List<Holding> Now, List<Holding> After)> CalculateAsync(CompanyEvent? extra, CancellationToken cancellationToken)
    {
        var (transactions, events) = await LoadAsync(cancellationToken);
        var now = HoldingCalculator.Calculate(transactions, events).Holdings;
        return (now, extra is null ? now : HoldingCalculator.Calculate(transactions, [.. events, extra]).Holdings);
    }

    public async Task<List<Sale>> CalculateSalesAsync(CancellationToken cancellationToken)
    {
        var (transactions, events) = await LoadAsync(cancellationToken);
        return HoldingCalculator.Calculate(transactions, events).Sales;
    }

    /// <summary>False for a buyout on a day when the account that was paid held no shares.</summary>
    public async Task<bool> IsSaleAsync(CompanyEvent buyout, CancellationToken cancellationToken)
    {
        var (transactions, events) = await LoadAsync(cancellationToken);
        return HoldingCalculator.Calculate(transactions, [.. events, buyout]).Sales.Exists(sale => sale.CompanyEventId == buyout.Id);
    }

    private async Task<(List<AccountTransaction> Transactions, List<CompanyEvent> Events)> LoadAsync(CancellationToken cancellationToken)
    {
        var transactions = await dbContext.Set<AccountTransaction>().AsNoTracking()
            .Where(item => item.Type == TransactionType.Buy || item.Type == TransactionType.Sell || item.Type == TransactionType.CompanyPayment)
            .ToListAsync(cancellationToken);
        var events = await dbContext.Set<CompanyEvent>().AsNoTracking()
            .Include(item => item.CashAccountTransaction)
            .ToListAsync(cancellationToken);
        return (transactions, events);
    }

    public async Task<HoldingNames> GetNamesAsync(CancellationToken cancellationToken) => new(
        await dbContext.Set<Account>().AsNoTracking().ToDictionaryAsync(account => account.Id, cancellationToken),
        await dbContext.Set<Security>().AsNoTracking().ToDictionaryAsync(security => security.Id, security => security.Name, cancellationToken));
}

public sealed record HoldingNames(IReadOnlyDictionary<Guid, Account> Accounts, IReadOnlyDictionary<Guid, string> Securities);
