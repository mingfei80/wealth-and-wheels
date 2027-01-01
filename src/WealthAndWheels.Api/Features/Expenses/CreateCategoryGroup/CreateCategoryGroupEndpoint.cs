using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.CreateCategoryGroup;

/// <summary>Adds a group at the end of the list.</summary>
public sealed class CreateCategoryGroupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/category-groups", HandleAsync)
            .WithName("CreateCategoryGroup")
            .WithValidation<CategoryGroupRequest>();

    private static async Task<Results<NoContent, ValidationProblem>> HandleAsync(
        CategoryGroupRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await dbContext.Set<CategoryGroup>().AnyAsync(group => group.Name == name, cancellationToken))
        {
            return ExpensesRules.NameInUse(name);
        }

        var lastPlace = await dbContext.Set<CategoryGroup>().MaxAsync(group => (int?)group.SortOrder, cancellationToken);
        dbContext.Add(new CategoryGroup { Name = name, SortOrder = (lastPlace ?? -1) + 1 });
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
