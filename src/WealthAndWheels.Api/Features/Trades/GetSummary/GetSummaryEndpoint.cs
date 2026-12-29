using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.GetSummary;

/// <summary>Shows what the accounts are worth, and where the return came from.</summary>
public sealed class GetSummaryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/summary", HandleAsync)
            .WithName("GetSummary");

    private static async Task<Ok<SummaryResponse>> HandleAsync(
        [AsParameters] SummaryFilter filter,
        HoldingReader holdingReader,
        PriceReader priceReader,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var accounts = await dbContext.Set<Account>().AsNoTracking()
            .Where(account => filter.AccountId == null || account.Id == filter.AccountId)
            .OrderBy(account => account.Code)
            .ToListAsync(cancellationToken);
        var cash = await dbContext.Set<AccountTransaction>().AsNoTracking()
            .Where(item => filter.AccountId == null || item.AccountId == filter.AccountId)
            .GroupBy(item => new { item.AccountId, item.TradeDate.Year, item.Type })
            .Select(group => new CashTotal(group.Key.AccountId, group.Key.Year, group.Key.Type, group.Sum(item => item.AmountGbp)))
            .ToListAsync(cancellationToken);
        var result = await holdingReader.CalculateAsync(cancellationToken);

        return TypedResults.Ok(SummaryCalculator.Calculate(
            accounts,
            cash,
            [.. result.Sales.Where(sale => filter.Includes(sale.AccountId))],
            [.. result.Holdings.Where(holding => filter.Includes(holding.AccountId))],
            await priceReader.GetAsync(cancellationToken)));
    }
}

public sealed record SummaryFilter(Guid? AccountId = null)
{
    public bool Includes(Guid accountId) => AccountId is null || accountId == AccountId;
}
