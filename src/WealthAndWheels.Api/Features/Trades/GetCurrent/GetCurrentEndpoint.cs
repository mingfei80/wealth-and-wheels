using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;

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
        CurrentReader currentReader,
        CancellationToken cancellationToken)
    {
        var (all, grouper) = await currentReader.GetAsync(cancellationToken);
        var holdings = all.Where(item => filter.AccountId is null || item.AccountId == filter.AccountId).ToList();
        var held = holdings.Where(item => item.Quantity > 0).ToList();
        var groups = grouper.Group(held, filter.GroupBy);
        var page = groups.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList();
        return TypedResults.Ok(new CurrentResponse(
            new PagedList<CurrentGroupResponse>(page, request.Page, request.PageSize, groups.Count),
            grouper.AddUp(held),
            holdings.Count(item => item.HasWarning)));
    }
}
