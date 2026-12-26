using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateAccount;

public sealed class CreateAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/accounts", HandleAsync)
            .WithName("CreateAccount")
            .WithValidation<CreateAccountRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        CreateAccountRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        // The foreign key doesn't check the owner. This query does, through the user filter.
        if (!await dbContext.Set<Broker>().AnyAsync(broker => broker.Id == request.BrokerId, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var code = TradesRules.NormalizeCode(request.Code);
        if (await dbContext.Set<Account>().AnyAsync(account => account.Code == code, cancellationToken))
        {
            return TradesRules.CodeInUse(code);
        }

        dbContext.Add(new Account
        {
            BrokerId = request.BrokerId,
            Code = code,
            Name = request.Name.Trim(),
            AccountType = request.AccountType,
            Note = request.Note,
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
