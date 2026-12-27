using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;

namespace WealthAndWheels.Api.Features.Trades.CreateCompanyEvent;

public sealed class CreateCompanyEventEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/company-events", HandleAsync)
            .WithName("CreateCompanyEvent")
            .WithValidation<CreateCompanyEventRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        CreateCompanyEventRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.CreateCompanyEventAsync(request, cancellationToken) is not { } companyEvent)
        {
            return TypedResults.NotFound();
        }

        if (await dbContext.IsAlreadyRecordedAsync(companyEvent, cancellationToken))
        {
            return TradesRules.EventProblem("This event is already recorded.");
        }

        dbContext.Add(companyEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
