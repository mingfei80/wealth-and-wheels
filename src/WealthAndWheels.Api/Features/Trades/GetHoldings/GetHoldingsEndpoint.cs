using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetHoldings;

/// <summary>Lists the shares held in each account. Holdings with a warning come first, then by account and company.</summary>
public sealed class GetHoldingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/holdings", HandleAsync)
            .WithName("GetHoldings")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<HoldingResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, HoldingReader reader, CancellationToken cancellationToken)
    {
        var holdings = (await reader.CalculateAsync(cancellationToken)).Holdings;
        var names = await reader.GetNamesAsync(cancellationToken);
        var items = holdings
            .OrderByDescending(holding => holding.HasWarning)
            .ThenBy(holding => names.Accounts[holding.AccountId].Code)
            .ThenBy(holding => names.Securities[holding.SecurityId])
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(holding => new HoldingResponse(
                holding.AccountId,
                names.Accounts[holding.AccountId].Code,
                names.Accounts[holding.AccountId].Name,
                holding.SecurityId,
                names.Securities[holding.SecurityId],
                holding.Quantity,
                holding.OversoldDate,
                holding.OpenPayment))
            .ToList();
        return TypedResults.Ok(new PagedList<HoldingResponse>(items, request.Page, request.PageSize, holdings.Count));
    }
}
