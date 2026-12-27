using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.DeleteCompanyEvent;

/// <summary>Removes an event. The transactions were never changed, so the holdings simply go back.</summary>
public sealed class DeleteCompanyEventEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapDelete("/company-events/{id:guid}", HandleAsync)
            .WithName("DeleteCompanyEvent");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var companyEvent = await dbContext.Set<CompanyEvent>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (companyEvent is null)
        {
            return TypedResults.NotFound();
        }

        if (await dbContext.Set<ApprovedSale>().AnyAsync(item => item.CompanyEventId == id, cancellationToken))
        {
            return TradesRules.SaleProblem("The sale from this event is approved. Undo the approval first.");
        }

        dbContext.Remove(companyEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
