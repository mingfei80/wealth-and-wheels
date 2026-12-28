using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetSaleYears;

namespace WealthAndWheels.Api.Features.Trades.LockYear;

/// <summary>Locks a finished year, so its approvals can't change.</summary>
public sealed class LockYearEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/sales/years/{year:int}/lock", HandleAsync)
            .WithName("LockYear");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        int year, SaleYearReader reader, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var found = (await reader.GetYearsAsync(cancellationToken)).Find(item => item.Year == year);
        if (found is null)
        {
            return TypedResults.NotFound();
        }

        if (found.IsLocked || found.LockProblem is not null)
        {
            return TradesRules.SaleProblem(found.IsLocked ? $"{year} is already locked." : found.LockProblem!);
        }

        dbContext.Add(new YearLock { Year = year, LockedAt = DateTimeOffset.UtcNow });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
