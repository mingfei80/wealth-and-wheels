using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.GetCurrent;

/// <summary>Shows what is held now, at the last known prices.</summary>
public sealed class GetCurrentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/current", HandleAsync)
            .WithName("GetCurrent")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<CurrentResponse>> HandleAsync(
        [AsParameters] PagedRequest request,
        [AsParameters] CurrentFilter filter,
        HoldingReader holdingReader,
        PriceReader priceReader,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var holdings = (await holdingReader.CalculateAsync(cancellationToken)).Holdings
            .Where(item => filter.AccountId is null || item.AccountId == filter.AccountId)
            .ToList();
        var held = holdings.Where(item => item.Quantity > 0).ToList();

        var grouper = new CurrentGrouper(
            await holdingReader.GetNamesAsync(cancellationToken),
            await dbContext.Set<Security>().AsNoTracking().ToDictionaryAsync(item => item.Id, cancellationToken),
            await priceReader.GetAsync(cancellationToken),
            await dbContext.Set<SellPlan>().AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Set<Reminder>().AsNoTracking()
                .Where(item => item.DoneAt == null && item.SecurityId != null).ToListAsync(cancellationToken),
            DateTimeOffset.UtcNow);
        var groups = grouper.Group(held, filter.GroupBy);
        var page = groups.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList();
        return TypedResults.Ok(new CurrentResponse(
            new PagedList<CurrentGroupResponse>(page, request.Page, request.PageSize, groups.Count),
            grouper.AddUp(held),
            holdings.Count(item => item.HasWarning)));
    }
}
