using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.DeleteSecurityName;

/// <summary>Forgets a name. When a broker's file has it again, the import asks which company it is.</summary>
public sealed class DeleteSecurityNameEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapDelete("/securities/names/{nameId:guid}", HandleAsync)
            .WithName("DeleteSecurityName");

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        Guid nameId, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var alias = await dbContext.Set<SecurityAlias>().SingleOrDefaultAsync(item => item.Id == nameId, cancellationToken);
        if (alias is null)
        {
            return TypedResults.NotFound();
        }

        dbContext.Remove(alias);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
