using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.CreateCompanyEvent;

public sealed class CreateCompanyEventEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/company-events", HandleAsync)
            .WithName("CreateCompanyEvent")
            .WithValidation<CreateCompanyEventRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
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

        if (companyEvent.Type == CompanyEventType.Buyout && !await reader.IsSaleAsync(companyEvent, cancellationToken))
        {
            return TradesRules.EventProblem("The account that was paid held no shares on this date. Check the date.");
        }

        dbContext.Add(companyEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
