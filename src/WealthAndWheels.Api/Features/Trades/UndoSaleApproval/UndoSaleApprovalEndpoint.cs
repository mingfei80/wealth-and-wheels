using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.ApproveSale;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.UndoSaleApproval;

/// <summary>Makes an approved sale a suggestion again.</summary>
public sealed class UndoSaleApprovalEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/sales/undo-approval", HandleAsync)
            .WithName("UndoSaleApproval");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        SaleKey key, SaleReader reader, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var approval = await dbContext.Set<ApprovedSale>().SingleOrDefaultAsync(
            item => item.AccountId == key.AccountId
                && item.AccountTransactionId == key.TransactionId && item.CompanyEventId == key.CompanyEventId,
            cancellationToken);
        if (approval is null)
        {
            return TypedResults.NotFound();
        }

        if ((await reader.GetLockedYearsAsync(cancellationToken)).Contains(approval.SaleDate.Year))
        {
            return TradesRules.SaleProblem($"{approval.SaleDate.Year} is locked.");
        }

        dbContext.Remove(approval);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
