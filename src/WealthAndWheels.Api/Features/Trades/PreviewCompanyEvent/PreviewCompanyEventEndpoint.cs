using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.CreateCompanyEvent;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.PreviewCompanyEvent;

/// <summary>Shows what an event would change. Saves nothing.</summary>
public sealed class PreviewCompanyEventEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/company-events/preview", HandleAsync)
            .WithName("PreviewCompanyEvent")
            .WithValidation<CreateCompanyEventRequest>();

    private static async Task<Results<Ok<List<HoldingChangeResponse>>, NotFound, ValidationProblem>> HandleAsync(
        CreateCompanyEventRequest request, AppDbContext dbContext, HoldingReader reader, CancellationToken cancellationToken)
    {
        if (await dbContext.CreateCompanyEventAsync(request, cancellationToken) is not { } companyEvent)
        {
            return TypedResults.NotFound();
        }

        if (await dbContext.IsAlreadyRecordedAsync(companyEvent, cancellationToken))
        {
            return TradesRules.EventProblem("This event is already recorded.");
        }

        var (now, after) = await reader.CalculateAsync(companyEvent, cancellationToken);
        var names = await reader.GetNamesAsync(cancellationToken);
        var changes = now.Concat(after)
            .Select(holding => (holding.AccountId, holding.SecurityId))
            .Distinct()
            .Select(key => new HoldingChangeResponse(
                names.Accounts[key.AccountId].Code, names.Securities[key.SecurityId], GetQuantity(now, key), GetQuantity(after, key)))
            .Where(change => change.QuantityBefore != change.QuantityAfter)
            .OrderBy(change => change.AccountCode).ThenBy(change => change.SecurityName)
            .ToList();
        return TypedResults.Ok(changes);
    }

    private static decimal GetQuantity(List<Holding> holdings, (Guid AccountId, Guid SecurityId) key) =>
        holdings.Find(holding => (holding.AccountId, holding.SecurityId) == key)?.Quantity ?? 0;
}
