using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.DeleteCategoryGroup;

/// <summary>Deletes a group, only if it is empty.</summary>
public sealed class DeleteCategoryGroupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapDelete("/category-groups/{id:guid}", HandleAsync)
            .WithName("DeleteCategoryGroup");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var group = await dbContext.Set<CategoryGroup>().Include(item => item.Categories)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (group is null)
        {
            return TypedResults.NotFound();
        }

        if (group.Categories.Count > 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Id"] = [$"{group.Name} still has categories. Move or join them first."],
            });
        }

        dbContext.Remove(group);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
