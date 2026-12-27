using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.CreateTransaction;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.UpdateTransaction;

/// <summary>Replaces every value of a transaction typed in by hand, so the request is the same as for adding one.</summary>
public sealed class UpdateTransactionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/transactions/{id:guid}", HandleAsync)
            .WithName("UpdateTransaction")
            .WithValidation<CreateTransactionRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, CreateTransactionRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var transaction = await dbContext.Set<AccountTransaction>()
            .Where(TransactionInput.IsManual)
            .SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (transaction is null || !await dbContext.AreLinksFoundAsync(request, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        if (await dbContext.IsUsedByEventAsync(id, cancellationToken))
        {
            return TradesRules.EventProblem("A company event uses this payment. Delete the event first.");
        }

        request.CopyTo(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
