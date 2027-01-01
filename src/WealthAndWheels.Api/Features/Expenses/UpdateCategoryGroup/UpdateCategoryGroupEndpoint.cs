using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.UpdateCategoryGroup;

/// <summary>Renames a group.</summary>
public sealed class UpdateCategoryGroupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPut("/category-groups/{id:guid}", HandleAsync)
            .WithName("UpdateCategoryGroup")
            .WithValidation<CategoryGroupRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, CategoryGroupRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var group = await dbContext.Set<CategoryGroup>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (group is null)
        {
            return TypedResults.NotFound();
        }

        group.Name = request.Name.Trim();
        if (await dbContext.Set<CategoryGroup>().AnyAsync(other => other.Name == group.Name && other.Id != id, cancellationToken))
        {
            return ExpensesRules.NameInUse(group.Name);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
