using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetSales;

/// <summary>Lists sales by date, with the profit and whether the user approved it.</summary>
public sealed class GetSalesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/sales", HandleAsync)
            .WithName("GetSales")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<SaleResponse>>> HandleAsync(
        [AsParameters] PagedRequest request,
        [AsParameters] SaleFilter filter,
        SaleReader saleReader,
        HoldingReader holdingReader,
        CancellationToken cancellationToken)
    {
        var sales = (await saleReader.GetSalesAsync(cancellationToken))
            .Where(item => (filter.Year is null || item.Sale.Date.Year == filter.Year)
                && (filter.AccountId is null || item.Sale.AccountId == filter.AccountId)
                && (filter.Status is null || item.Status == filter.Status))
            .ToList();
        if (request.SortDirection == SortDirection.Desc)
        {
            sales.Reverse();
        }

        var names = await holdingReader.GetNamesAsync(cancellationToken);
        var items = sales
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(item => new SaleResponse(
                item.Sale.AccountId,
                names.Accounts[item.Sale.AccountId].Code,
                names.Accounts[item.Sale.AccountId].Name,
                names.Securities[item.Sale.SecurityId],
                item.Sale.TransactionId,
                item.Sale.CompanyEventId,
                item.Sale.Date,
                item.Sale.Quantity,
                item.Sale.ProceedsGbp,
                item.Sale.CostGbp,
                item.ProfitGbp,
                item.Sale.DaysHeld,
                item.Status,
                item.Approval is { } approval ? approval.ProceedsGbp - approval.CostGbp : null,
                item.Sale.HasWarning))
            .ToList();
        return TypedResults.Ok(new PagedList<SaleResponse>(items, request.Page, request.PageSize, sales.Count));
    }
}
