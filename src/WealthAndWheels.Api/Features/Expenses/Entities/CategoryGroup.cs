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
}
