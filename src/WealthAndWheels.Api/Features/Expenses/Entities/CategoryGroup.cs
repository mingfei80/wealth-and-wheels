using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

/// <summary>A heading for some categories, such as "Food".</summary>
public sealed class CategoryGroup : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public required string Name { get; set; }

    /// <summary>The place in the list. The lowest number comes first.</summary>
    public int SortOrder { get; set; }

    public List<Category> Categories { get; init; } = [];

    /// <summary>Puts a new category, or one from another group, in the last place. Needs the categories to be loaded.</summary>
    public void Add(Category category)
    {
        category.SortOrder = Categories.Count == 0 ? 0 : Categories.Max(item => item.SortOrder) + 1;
        Categories.Add(category);
    }
}
