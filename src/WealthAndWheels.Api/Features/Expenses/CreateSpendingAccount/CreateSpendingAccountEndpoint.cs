using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.CreateSpendingAccount;

public sealed class CreateSpendingAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/accounts", HandleAsync)
            .WithName("CreateSpendingAccount")
            .WithValidation<SpendingAccountRequest>();

    private static async Task<Results<NoContent, ValidationProblem>> HandleAsync(
        SpendingAccountRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var account = new SpendingAccount();
        request.CopyTo(account);
        if (await dbContext.Set<SpendingAccount>().AnyAsync(other => other.Name == account.Name, cancellationToken))
        {
            return ExpensesRules.NameInUse(account.Name);
        }

        dbContext.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
