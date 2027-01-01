using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.UpdateSpendingAccount;

public sealed class UpdateSpendingAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPut("/accounts/{id:guid}", HandleAsync)
            .WithName("UpdateSpendingAccount")
            .WithValidation<SpendingAccountRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, SpendingAccountRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var account = await dbContext.Set<SpendingAccount>().SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
        {
            return TypedResults.NotFound();
        }

        request.CopyTo(account);
        if (await dbContext.Set<SpendingAccount>().AnyAsync(a => a.Name == account.Name && a.Id != id, cancellationToken))
        {
            return ExpensesRules.NameInUse(account.Name);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
