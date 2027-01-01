using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.SaveCategoryOrder;

/// <summary>Saves the order of the groups, and of the categories in each group.</summary>
public sealed class SaveCategoryOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPut("/categories/order", HandleAsync)
            .WithName("SaveCategoryOrder")
            .WithValidation<CategoryOrderRequest>();

    private static async Task<Results<NoContent, ValidationProblem>> HandleAsync(
        CategoryOrderRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var groups = await dbContext.Set<CategoryGroup>().Include(group => group.Categories).ToListAsync(cancellationToken);

        // Refuse a list from a page that is out of date, or a category would lose its place.
        if (!HasSame(groups.Select(group => group.Id), request.Groups.Select(group => group.Id))
            || !groups.TrueForAll(group => HasSame(
                group.Categories.Select(category => category.Id), request.Groups.Single(item => item.Id == group.Id).CategoryIds)))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Groups"] = ["The categories were changed somewhere else. Reload the page and try again."],
            });
        }

        for (var i = 0; i < request.Groups.Count; i++)
        {
            var group = groups.Single(item => item.Id == request.Groups[i].Id);
            group.SortOrder = i;
            for (var j = 0; j < group.Categories.Count; j++)
            {
                group.Categories.Single(category => category.Id == request.Groups[i].CategoryIds[j]).SortOrder = j;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static bool HasSame(IEnumerable<Guid> saved, IEnumerable<Guid> sent) => saved.Order().SequenceEqual(sent.Order());
}
