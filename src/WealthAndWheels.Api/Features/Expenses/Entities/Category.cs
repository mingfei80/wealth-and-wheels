using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

/// <summary>What money was spent on, such as "Groceries". Not where: that is the shop.</summary>
public sealed class Category : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid CategoryGroupId { get; set; }

    public required string Name { get; set; }

    /// <summary>The place in its group. The lowest number comes first.</summary>
    public int SortOrder { get; set; }
}
