using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.SavePrices;

/// <summary>Sets the tickers of companies, or prices that the user types in.</summary>
public sealed class SavePricesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/prices", HandleAsync)
            .WithName("SavePrices")
            .WithValidation<SavePricesRequest>()
            .AddEndpointFilter<PriceProviderFilter>();

    private static async Task<Results<Ok<SavePricesResponse>, NotFound>> HandleAsync(
        SavePricesRequest request, PriceUpdater updater, CancellationToken cancellationToken) =>
        await updater.SaveAsync(request.Prices, cancellationToken) is { } unknown
            ? TypedResults.Ok(new SavePricesResponse(unknown))
            : TypedResults.NotFound();
}

public sealed record SavePricesRequest(IReadOnlyList<PriceChoice> Prices);

/// <param name="UnknownTickers">The companies that weren't changed, because the price provider doesn't know their ticker.</param>
public sealed record SavePricesResponse(IReadOnlyList<Guid> UnknownTickers);
