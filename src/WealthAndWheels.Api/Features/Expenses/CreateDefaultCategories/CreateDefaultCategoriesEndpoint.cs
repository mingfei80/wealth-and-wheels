using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.CreateDefaultCategories;

/// <summary>Gives the user the groups and categories to start with. Does nothing if they already have a group.</summary>
public sealed class CreateDefaultCategoriesEndpoint : IEndpoint
{
    /// <summary>The list in docs/modules/expenses.md#groups-and-categories, in this order.</summary>
    private static readonly (string Group, string[] Categories)[] _defaults =
    [
        ("Home", ["Mortgage", "Council tax", "Energy & water", "Property charges", "Insurance", "Phone, broadband & subscriptions", "Home & DIY"]),
        ("Food", ["Groceries", "Eating out"]),
        ("Getting around", ["Fuel", "Car costs", "Train, bus & parking"]),
        ("Personal", ["Clothes & shoes", "Health", "Beauty & hair", "Online shopping"]),
        ("Family & fun", ["Kids & school", "Money to family", "Days out", "Holidays"]),
        ("Other", ["Cash", "Bank fees & interest", "Everything else"]),
    ];

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/categories/defaults", HandleAsync)
            .WithName("CreateDefaultCategories");

    private static async Task<NoContent> HandleAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!await dbContext.Set<CategoryGroup>().AnyAsync(cancellationToken))
        {
            dbContext.AddRange(_defaults.Select((item, groupIndex) => new CategoryGroup
            {
                Name = item.Group,
                SortOrder = groupIndex,
                Categories = [.. item.Categories.Select((name, index) => new Category { Name = name, SortOrder = index })],
            }));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return TypedResults.NoContent();
    }
}
