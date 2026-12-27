using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.AddSecurityName;

/// <summary>Adds an old or other name to a company, so a search finds it and an import suggests it.</summary>
public sealed class AddSecurityNameEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/securities/{id:guid}/names", HandleAsync)
            .WithName("AddSecurityName")
            .WithValidation<AddSecurityNameRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, AddSecurityNameRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!await dbContext.Set<Security>().AnyAsync(security => security.Id == id, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var name = request.Name.Trim();
        var owner = await dbContext.Set<Security>()
            .Where(security => security.Name == name || security.Aliases.Any(alias => alias.Name == name))
            .Select(security => security.Name)
            .FirstOrDefaultAsync(cancellationToken);
        if (owner is not null)
        {
            return TradesRules.NameProblem($"This is already a name of {owner}.");
        }

        dbContext.Add(new SecurityAlias { SecurityId = id, Name = name });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
