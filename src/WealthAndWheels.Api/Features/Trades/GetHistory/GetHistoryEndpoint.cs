using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetHistory;

/// <summary>Shows approved sales with the income on their shares, added up by year or by company.</summary>
public sealed class GetHistoryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/history", HandleAsync)
            .WithName("GetHistory")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<HistoryResponse>> HandleAsync(
        [AsParameters] PagedRequest request,
        [AsParameters] HistoryFilter filter,
        SaleReader saleReader,
        HoldingReader holdingReader,
        CancellationToken cancellationToken)
    {
        var result = await holdingReader.CalculateAsync(cancellationToken);
        var sales = (await saleReader.ReviewAsync(result.Sales, cancellationToken))
            .Where(item => filter.Includes(item.Sale.Date, item.Sale.AccountId, item.Sale.SecurityId))
            .ToList();
        var approved = sales.Where(item => item.Approval is not null).ToList();
        var otherIncome = result.OtherIncome.Where(item => filter.Includes(item.Line.Date, item.AccountId, item.Line.SecurityId)).ToList();

        var groups = HistoryGrouper.Group(approved, otherIncome, filter.GroupBy, await holdingReader.GetNamesAsync(cancellationToken));
        var page = groups.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList();
        return TypedResults.Ok(new HistoryResponse(
            new PagedList<HistoryGroupResponse>(page, request.Page, request.PageSize, groups.Count),
            HistoryGrouper.AddUp(approved, otherIncome),
            sales.Count - approved.Count,
            result.Holdings.Where(item => filter.Includes(item.AccountId, item.SecurityId)).Sum(item => item.IncomeGbp)));
    }
}
