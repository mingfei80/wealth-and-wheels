using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetSecurities;

/// <summary>Lists companies and funds by name. <c>search</c> looks in the name, other names, ticker and ISIN.</summary>
public sealed class GetSecuritiesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/securities", HandleAsync)
            .WithName("GetSecurities")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<SecurityResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, string? search, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var securities = dbContext.Set<Security>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            securities = securities.Where(security =>
                security.Name.Contains(text) || security.Ticker!.Contains(text) || security.Isin!.Contains(text)
                || security.Aliases.Any(alias => alias.Name.Contains(text)));
        }

        var sorted = request.SortDirection == SortDirection.Desc
            ? securities.OrderByDescending(security => security.Name)
            : securities.OrderBy(security => security.Name);

        var items = await sorted.ThenBy(security => security.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(security => new SecurityResponse(
                security.Id, security.Name, security.Ticker, security.Isin, security.QuoteCurrency,
                dbContext.Set<AccountTransaction>().Count(transaction => transaction.SecurityId == security.Id),
                security.Aliases.OrderBy(alias => alias.Name)
                    .Select(alias => new SecurityNameResponse(
                        alias.Id, alias.Name,
                        dbContext.Set<Broker>().Where(broker => broker.Id == alias.BrokerId).Select(broker => broker.Code).FirstOrDefault()))
                    .ToList()))
            .ToListAsync(cancellationToken);

        var totalCount = await securities.CountAsync(cancellationToken);
        return TypedResults.Ok(new PagedList<SecurityResponse>(items, request.Page, request.PageSize, totalCount));
    }
}
