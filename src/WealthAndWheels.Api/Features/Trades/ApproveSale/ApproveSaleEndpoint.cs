using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.ApproveSales;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.ApproveSale;

/// <summary>Approves one sale, or approves it again after a change.</summary>
public sealed class ApproveSaleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/sales/approve", HandleAsync)
            .WithName("ApproveSale");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        SaleKey key, SaleApprover approver, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var (approved, problems) = await approver.ApproveAsync(key.IsFor, cancellationToken);
        if (problems.Count > 0)
        {
            return TradesRules.SaleProblem(problems[0]);
        }

        if (approved == 0)
        {
            return TypedResults.NotFound();
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}

/// <summary>Says which sale: an account, with a transaction or a company event.</summary>
public sealed record SaleKey(Guid AccountId, Guid? TransactionId = null, Guid? CompanyEventId = null)
{
    public bool IsFor(Sale sale) =>
        (sale.AccountId, sale.TransactionId, sale.CompanyEventId) == (AccountId, TransactionId, CompanyEventId);
}
