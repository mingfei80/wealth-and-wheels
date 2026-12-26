using System.Linq.Expressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetTransactions;

/// <summary>
/// Lists transactions. Sorts by <c>tradeDate</c> (the default), <c>accountCode</c>, <c>securityName</c>,
/// <c>type</c> or <c>amountGbp</c>.
/// </summary>
public sealed class GetTransactionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/transactions", HandleAsync)
            .WithName("GetTransactions")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<TransactionResponse>>> HandleAsync(
        [AsParameters] PagedRequest request,
        [AsParameters] TransactionFilter filter,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var transactions = dbContext.Set<AccountTransaction>().AsNoTracking().Where(transaction =>
            (filter.AccountId == null || transaction.AccountId == filter.AccountId)
            && (filter.SecurityId == null || transaction.SecurityId == filter.SecurityId)
            && (filter.Type == null || transaction.Type == filter.Type)
            && (filter.FromDate == null || transaction.TradeDate >= filter.FromDate)
            && (filter.ToDate == null || transaction.TradeDate <= filter.ToDate));

        // The id comes last, so rows with equal values keep one order across pages.
        var items = await Sort(transactions, request)
            .ThenByDescending(transaction => transaction.TradeDate)
            .ThenBy(transaction => transaction.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(transaction => new TransactionResponse(
                transaction.Id,
                transaction.AccountId,
                transaction.Account.Code,
                transaction.Account.Name,
                transaction.SecurityId,
                transaction.Security!.Name,
                transaction.Type,
                transaction.TradeDate,
                transaction.Quantity,
                transaction.UnitPrice,
                transaction.PriceCurrency,
                transaction.DisplayPriceUsd,
                transaction.FeesGbp,
                transaction.AmountGbp,
                transaction.Note,
                transaction.SourceReference == null && transaction.RowHash == null))
            .ToListAsync(cancellationToken);

        var totalCount = await transactions.CountAsync(cancellationToken);
        return TypedResults.Ok(new PagedList<TransactionResponse>(items, request.Page, request.PageSize, totalCount));
    }

    private static IOrderedQueryable<AccountTransaction> Sort(IQueryable<AccountTransaction> transactions, PagedRequest request)
    {
        return request.SortBy?.ToUpperInvariant() switch
        {
            "ACCOUNTCODE" => By(transaction => transaction.Account.Code),
            "SECURITYNAME" => By(transaction => transaction.Security!.Name),
            "TYPE" => By(transaction => transaction.Type),
            "AMOUNTGBP" => By(transaction => transaction.AmountGbp),
            _ => By(transaction => transaction.TradeDate),
        };

        IOrderedQueryable<AccountTransaction> By<TKey>(Expression<Func<AccountTransaction, TKey>> key) =>
            request.SortDirection == SortDirection.Desc ? transactions.OrderByDescending(key) : transactions.OrderBy(key);
    }
}
