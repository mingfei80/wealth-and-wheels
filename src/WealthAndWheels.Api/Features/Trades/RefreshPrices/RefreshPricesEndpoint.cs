using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.RefreshPrices;

/// <summary>Updates the saved prices of everything that is held.</summary>
public sealed class RefreshPricesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/prices/refresh", HandleAsync)
            .WithName("RefreshPrices")
            .AddEndpointFilter<PriceProviderFilter>();

    private static async Task<NoContent> HandleAsync(PriceUpdater updater, CancellationToken cancellationToken)
    {
        await updater.RefreshAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
