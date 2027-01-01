using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetPayments;

/// <summary>
/// Every filter is optional. Both dates are included. The search looks for a part of the description or the shop name.
/// To sort means spending without a category.
/// </summary>
public sealed record PaymentFilter(
    Guid? SpendingAccountId = null,
    string? Search = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    PaymentType? Type = null,
    Guid? CategoryId = null,
    bool IsToSort = false);
