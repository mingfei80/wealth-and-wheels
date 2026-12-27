using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.MoveSecurityName;

/// <summary>
/// Gives a name to another company. Only later imports use it: transactions don't remember the name they were
/// imported with, so the saved ones stay.
/// </summary>
public sealed class MoveSecurityNameEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/securities/names/{nameId:guid}", HandleAsync)
            .WithName("MoveSecurityName");

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        Guid nameId, MoveSecurityNameRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var alias = await dbContext.Set<SecurityAlias>().SingleOrDefaultAsync(item => item.Id == nameId, cancellationToken);
        if (alias is null
            || !await dbContext.Set<Security>().AnyAsync(security => security.Id == request.SecurityId, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        alias.SecurityId = request.SecurityId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
