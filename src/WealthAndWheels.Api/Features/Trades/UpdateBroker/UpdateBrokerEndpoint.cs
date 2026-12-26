using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.UpdateBroker;

public sealed class UpdateBrokerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/brokers/{id:guid}", HandleAsync)
            .WithName("UpdateBroker")
            .WithValidation<UpdateBrokerRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, UpdateBrokerRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var broker = await dbContext.Set<Broker>().SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (broker is null)
        {
            return TypedResults.NotFound();
        }

        var code = TradesRules.NormalizeCode(request.Code);
        if (await dbContext.Set<Broker>().AnyAsync(b => b.Code == code && b.Id != id, cancellationToken))
        {
            return TradesRules.CodeInUse(code);
        }

        broker.Code = code;
        broker.Name = request.Name.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
