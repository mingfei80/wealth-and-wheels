using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetCompanyEvents;

/// <summary>Lists company events by date.</summary>
public sealed class GetCompanyEventsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/company-events", HandleAsync)
            .WithName("GetCompanyEvents")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<CompanyEventResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var events = dbContext.Set<CompanyEvent>().AsNoTracking();
        var sorted = request.SortDirection == SortDirection.Desc
            ? events.OrderByDescending(item => item.EffectiveDate)
            : events.OrderBy(item => item.EffectiveDate);
        var items = await sorted.ThenBy(item => item.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(item => new CompanyEventResponse(
                item.Id,
                item.Type,
                item.EffectiveDate,
                item.Security.Name,
                item.SharesBefore,
                item.SharesAfter,
                item.NewSecurity!.Name,
                item.CashAccountTransactionId,
                item.CashAccountTransaction!.Account.Code,
                item.CashAccountTransaction!.AmountGbp,
                item.Quantity,
                item.Note))
            .ToListAsync(cancellationToken);

        var totalCount = await events.CountAsync(cancellationToken);
        return TypedResults.Ok(new PagedList<CompanyEventResponse>(items, request.Page, request.PageSize, totalCount));
    }
}
