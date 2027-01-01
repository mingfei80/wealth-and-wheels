using WealthAndWheels.Api.Common.Pagination;

namespace WealthAndWheels.Api.Features.Expenses.GetPaymentsToSort;

/// <summary>One page of shops. The count and the amount are of every payment to sort, not only of this page.</summary>
public sealed record PaymentsToSortResponse(PagedList<ShopToSortResponse> Shops, int PaymentCount, decimal AmountGbp);

/// <summary>
/// Payments that one new shop rule with this text would sort. The amount is negative if more money came in than went out.
/// </summary>
public sealed record ShopToSortResponse(
    string MatchText,
    string LatestDescription,
    DateOnly LatestDate,
    int PaymentCount,
    decimal AmountGbp,
    Guid? SuggestedCategoryId,
    string? SuggestedCategoryName);
