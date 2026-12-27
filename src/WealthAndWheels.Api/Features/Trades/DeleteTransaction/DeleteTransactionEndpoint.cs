using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.DeleteTransaction;

/// <summary>Deletes a transaction typed in by hand.</summary>
public sealed class DeleteTransactionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapDelete("/transactions/{id:guid}", HandleAsync)
            .WithName("DeleteTransaction");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var transaction = await dbContext.Set<AccountTransaction>()
            .Where(TransactionInput.IsManual)
            .SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        if (await dbContext.IsUsedByEventAsync(id, cancellationToken))
        {
            return TradesRules.EventProblem("A company event uses this payment. Delete the event first.");
        }

        dbContext.Remove(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
