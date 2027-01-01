using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetCategories;

/// <summary>Lists the groups with their categories, in the user's own order.</summary>
public sealed class GetCategoriesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapGet("/categories", HandleAsync)
            .WithName("GetCategories")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<CategoryGroupResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var groups = dbContext.Set<CategoryGroup>().AsNoTracking();
        var sorted = request.SortDirection == SortDirection.Desc
            ? groups.OrderByDescending(group => group.SortOrder)
            : groups.OrderBy(group => group.SortOrder);

        // Two places can have the same number. Names are unique, so the order is always the same.
        var items = await sorted.ThenBy(group => group.Name)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(group => new CategoryGroupResponse(
                group.Id,
                group.Name,
                group.Categories
                    .OrderBy(category => category.SortOrder).ThenBy(category => category.Name)
                    .Select(category => new CategoryResponse(
                        category.Id,
                        category.Name,
                        dbContext.Set<Payment>().Count(payment => payment.CategoryId == category.Id)))
                    .ToList()))
            .ToListAsync(cancellationToken);

        var totalCount = await groups.CountAsync(cancellationToken);
        return TypedResults.Ok(new PagedList<CategoryGroupResponse>(items, request.Page, request.PageSize, totalCount));
    }
}
