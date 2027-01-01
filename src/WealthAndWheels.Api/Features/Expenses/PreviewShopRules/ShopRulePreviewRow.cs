using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.PreviewShopRules;

/// <summary>One line of the file, and what loading it would do.</summary>
public sealed record ShopRulePreviewRow(
    int LineNumber, ShopRuleRowStatus Status, string? Message, string MatchText, string? ShopName, string? Type, string? CategoryName);
