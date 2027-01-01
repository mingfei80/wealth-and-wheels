using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetSpendingAccounts;

/// <summary>Lists the accounts. Sorts by <c>name</c> (the default) or <c>accountType</c>.</summary>
public sealed class GetSpendingAccountsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapGet("/accounts", HandleAsync)
            .WithName("GetSpendingAccounts")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<SpendingAccountResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var accounts = dbContext.Set<SpendingAccount>().AsNoTracking();
        var isDescending = request.SortDirection == SortDirection.Desc;

        // A name is unique, so the order is always the same.
        var sorted = (string.Equals(request.SortBy, "accountType", StringComparison.OrdinalIgnoreCase), isDescending) switch
        {
            (true, false) => accounts.OrderBy(account => account.AccountType).ThenBy(account => account.Name),
            (true, true) => accounts.OrderByDescending(account => account.AccountType).ThenBy(account => account.Name),
            (false, false) => accounts.OrderBy(account => account.Name),
            (false, true) => accounts.OrderByDescending(account => account.Name),
        };

        var items = await sorted
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(account => new SpendingAccountResponse(
                account.Id, account.Name, account.AccountType, account.FileFormat, account.Note,
                dbContext.Set<StatementImport>().Where(import => import.SpendingAccountId == account.Id)
                    .Max(import => (DateOnly?)import.PeriodEndDate)))
            .ToListAsync(cancellationToken);

        var totalCount = await accounts.CountAsync(cancellationToken);
        return TypedResults.Ok(new PagedList<SpendingAccountResponse>(items, request.Page, request.PageSize, totalCount));
    }
}
