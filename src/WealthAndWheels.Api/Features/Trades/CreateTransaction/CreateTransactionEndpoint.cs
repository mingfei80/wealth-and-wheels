using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.CreateTransaction;

public sealed class CreateTransactionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/transactions", HandleAsync)
            .WithName("CreateTransaction")
            .WithValidation<CreateTransactionRequest>();

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        CreateTransactionRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        // The foreign keys don't check the owner. These queries do, through the user filter.
        var isAccountFound = await dbContext.Set<Account>().AnyAsync(account => account.Id == request.AccountId, cancellationToken);
        var isSecurityFound = request.SecurityId is null
            || await dbContext.Set<Security>().AnyAsync(security => security.Id == request.SecurityId, cancellationToken);
        if (!isAccountFound || !isSecurityFound)
        {
            return TypedResults.NotFound();
        }

        var price = request.UnitPrice is { } entered ? PriceConverter.Convert(entered.Amount, entered.Unit) : null;

        dbContext.Add(new AccountTransaction
        {
            AccountId = request.AccountId,
            SecurityId = request.SecurityId,
            Type = request.Type,
            TradeDate = request.TradeDate,
            Quantity = request.Quantity,
            UnitPrice = price?.Amount,
            PriceCurrency = price?.Currency,
            DisplayPriceUsd = request.DisplayPriceUsd,
            FeesGbp = request.FeesGbp,
            AmountGbp = IsCashOut(request.Type) ? -request.AmountGbp : request.AmountGbp,
            Note = request.Note,
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static bool IsCashOut(TransactionType type) =>
        type is TransactionType.Buy or TransactionType.Fee or TransactionType.Tax or TransactionType.Withdrawal;
}
