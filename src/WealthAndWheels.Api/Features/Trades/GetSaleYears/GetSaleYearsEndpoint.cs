using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;

namespace WealthAndWheels.Api.Features.Trades.GetSaleYears;

/// <summary>Lists the years with sales, newest first.</summary>
public sealed class GetSaleYearsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/sales/years", HandleAsync)
            .WithName("GetSaleYears")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<SaleYearResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, SaleYearReader reader, CancellationToken cancellationToken)
    {
        var years = await reader.GetYearsAsync(cancellationToken);
        var items = years.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList();
        return TypedResults.Ok(new PagedList<SaleYearResponse>(items, request.Page, request.PageSize, years.Count));
    }
}
