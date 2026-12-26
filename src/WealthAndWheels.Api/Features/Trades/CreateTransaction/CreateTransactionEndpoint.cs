using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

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
        if (!await dbContext.AreLinksFoundAsync(request, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var transaction = new AccountTransaction();
        request.CopyTo(transaction);
        dbContext.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
