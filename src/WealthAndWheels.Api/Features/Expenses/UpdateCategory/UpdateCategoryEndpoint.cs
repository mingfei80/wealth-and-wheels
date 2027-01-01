using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.UpdateCategory;

/// <summary>Renames a category, or moves it to the end of another group. Its payments stay with it.</summary>
public sealed class UpdateCategoryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPut("/categories/{id:guid}", HandleAsync)
            .WithName("UpdateCategory")
            .WithValidation<CategoryRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, CategoryRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var category = await dbContext.Set<Category>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        var group = await dbContext.Set<CategoryGroup>().Include(item => item.Categories)
            .SingleOrDefaultAsync(item => item.Id == request.CategoryGroupId, cancellationToken);
        if (category is null || group is null)
        {
            return TypedResults.NotFound();
        }

        category.Name = request.Name.Trim();
        if (await dbContext.Set<Category>().AnyAsync(other => other.Name == category.Name && other.Id != id, cancellationToken))
        {
            return ExpensesRules.NameInUse(category.Name);
        }

        if (category.CategoryGroupId != group.Id)
        {
            group.Add(category);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
