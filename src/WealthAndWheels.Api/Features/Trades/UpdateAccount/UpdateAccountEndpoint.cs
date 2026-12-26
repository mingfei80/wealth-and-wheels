using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.UpdateAccount;

/// <summary>Changes an account's details. An account can't move to another broker.</summary>
public sealed class UpdateAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/accounts/{id:guid}", HandleAsync)
            .WithName("UpdateAccount")
            .WithValidation<UpdateAccountRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, UpdateAccountRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var account = await dbContext.Set<Account>().SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
        {
            return TypedResults.NotFound();
        }

        var code = TradesRules.NormalizeCode(request.Code);
        if (await dbContext.Set<Account>().AnyAsync(a => a.Code == code && a.Id != id, cancellationToken))
        {
            return TradesRules.CodeInUse(code);
        }

        account.Code = code;
        account.Name = request.Name.Trim();
        account.AccountType = request.AccountType;
        account.Note = request.Note;
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
