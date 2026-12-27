using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.JoinSecurity;

/// <summary>
/// Joins two companies that are really one. The transactions and names move to the company that is kept, and the
/// other one is removed. Everything is saved together, or nothing is.
/// </summary>
public sealed class JoinSecurityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/securities/{id:guid}/join", HandleAsync)
            .WithName("JoinSecurity");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, JoinSecurityRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (id == request.IntoSecurityId)
        {
            return TradesRules.NameProblem("Choose another company.");
        }

        var securities = await dbContext.Set<Security>()
            .Include(security => security.Aliases)
            .Where(security => security.Id == id || security.Id == request.IntoSecurityId)
            .ToDictionaryAsync(security => security.Id, cancellationToken);
        if (!securities.TryGetValue(id, out var removed) || !securities.TryGetValue(request.IntoSecurityId, out var kept))
        {
            return TypedResults.NotFound();
        }

        if (removed.Isin is not null && kept.Isin is not null && removed.Isin != kept.Isin)
        {
            return TradesRules.NameProblem("These have different ISINs, so they are different companies or share classes.");
        }

        var transactions = await dbContext.Set<AccountTransaction>()
            .Where(transaction => transaction.SecurityId == id).ToListAsync(cancellationToken);
        transactions.ForEach(transaction => transaction.SecurityId = kept.Id);

        var names = removed.Aliases.ToList();
        names.ForEach(alias => alias.SecurityId = kept.Id);
        if (!names.Concat(kept.Aliases).Select(alias => alias.Name).Append(kept.Name).Contains(removed.Name, StringComparer.OrdinalIgnoreCase))
        {
            dbContext.Add(new SecurityAlias { SecurityId = kept.Id, Name = removed.Name });
        }

        kept.Isin ??= removed.Isin;
        kept.Ticker ??= removed.Ticker;
        kept.DelistedDate ??= removed.DelistedDate;
        dbContext.Remove(removed);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
