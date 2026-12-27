using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetBrokers;

/// <summary>Lists brokers with their accounts. Sorts by <c>code</c> (the default) or <c>name</c>.</summary>
public sealed class GetBrokersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/brokers", HandleAsync)
            .WithName("GetBrokers")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<BrokerResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var brokers = dbContext.Set<Broker>().AsNoTracking();
        var isDescending = request.SortDirection == SortDirection.Desc;

        // Shorter codes first, so T2 comes before T10.
        var sorted = (string.Equals(request.SortBy, "name", StringComparison.OrdinalIgnoreCase), isDescending) switch
        {
            (true, false) => brokers.OrderBy(broker => broker.Name).ThenBy(broker => broker.Id),
            (true, true) => brokers.OrderByDescending(broker => broker.Name).ThenBy(broker => broker.Id),
            (false, false) => brokers.OrderBy(broker => broker.Code.Length).ThenBy(broker => broker.Code),
            (false, true) => brokers.OrderByDescending(broker => broker.Code.Length).ThenByDescending(broker => broker.Code),
        };

        var items = await sorted
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(broker => new BrokerResponse(
                broker.Id,
                broker.Code,
                broker.Name,
                broker.Accounts
                    .OrderBy(account => account.Code.Length).ThenBy(account => account.Code)
                    .Select(account => new AccountResponse(
                        account.Id, account.Code, account.Name, account.AccountType, account.Note,

                        // With two kinds of file, the one that is furthest behind.
                        dbContext.Set<ImportBatch>().Where(batch => batch.AccountId == account.Id)
                            .GroupBy(batch => batch.FileKind)
                            .Select(kind => kind.Max(batch => (DateOnly?)batch.PeriodEndDate))
                            .Min()))
                    .ToList()))
            .ToListAsync(cancellationToken);

        var totalCount = await brokers.CountAsync(cancellationToken);
        return TypedResults.Ok(new PagedList<BrokerResponse>(items, request.Page, request.PageSize, totalCount));
    }
}
