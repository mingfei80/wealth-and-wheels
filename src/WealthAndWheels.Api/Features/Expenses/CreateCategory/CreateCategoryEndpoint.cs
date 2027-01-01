using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.CreateCategory;

/// <summary>Adds a category at the end of its group.</summary>
public sealed class CreateCategoryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/categories", HandleAsync)
            .WithName("CreateCategory")
            .WithValidation<CategoryRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        CategoryRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var group = await dbContext.Set<CategoryGroup>().Include(item => item.Categories)
            .SingleOrDefaultAsync(item => item.Id == request.CategoryGroupId, cancellationToken);
        if (group is null)
        {
            return TypedResults.NotFound();
        }

        var name = request.Name.Trim();
        if (await dbContext.Set<Category>().AnyAsync(category => category.Name == name, cancellationToken))
        {
            return ExpensesRules.NameInUse(name);
        }

        group.Add(new Category { Name = name });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
