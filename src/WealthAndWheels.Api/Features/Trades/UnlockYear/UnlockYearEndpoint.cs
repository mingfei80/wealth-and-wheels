using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.UnlockYear;

/// <summary>Removes the lock of a year. The approvals stay.</summary>
public sealed class UnlockYearEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapDelete("/sales/years/{year:int}/lock", HandleAsync)
            .WithName("UnlockYear");

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        int year, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var yearLock = await dbContext.Set<YearLock>().SingleOrDefaultAsync(item => item.Year == year, cancellationToken);
        if (yearLock is null)
        {
            return TypedResults.NotFound();
        }

        dbContext.Remove(yearLock);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
