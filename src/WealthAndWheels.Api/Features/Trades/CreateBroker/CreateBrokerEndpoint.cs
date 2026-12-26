using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateBroker;

public sealed class CreateBrokerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/brokers", HandleAsync)
            .WithName("CreateBroker")
            .WithValidation<CreateBrokerRequest>();

    private static async Task<Results<NoContent, ValidationProblem>> HandleAsync(
        CreateBrokerRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var code = TradesRules.NormalizeCode(request.Code);
        if (await dbContext.Set<Broker>().AnyAsync(broker => broker.Code == code, cancellationToken))
        {
            return TradesRules.CodeInUse(code);
        }

        dbContext.Add(new Broker { Code = code, Name = request.Name.Trim() });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
