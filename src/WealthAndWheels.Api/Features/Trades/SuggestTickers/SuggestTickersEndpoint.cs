using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.SuggestTickers;

/// <summary>Searches the price provider for a company, with its ISIN or its names.</summary>
public sealed class SuggestTickersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/securities/{id:guid}/tickers", HandleAsync)
            .WithName("SuggestTickers")
            .AddEndpointFilter<PriceProviderFilter>();

    private static async Task<Results<Ok<List<TickerSuggestion>>, NotFound>> HandleAsync(
        Guid id, AppDbContext dbContext, TickerFinder finder, CancellationToken cancellationToken)
    {
        var security = await dbContext.Set<Security>().AsNoTracking()
            .Include(item => item.Aliases)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return security is null ? TypedResults.NotFound() : TypedResults.Ok(await finder.FindAsync(security, cancellationToken));
    }
}
