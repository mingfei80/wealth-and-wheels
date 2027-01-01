using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetPayments;

/// <summary>
/// One page of payments. The two totals are of every payment that matches the filter, not only of this page,
/// and neither has a minus sign.
/// </summary>
public sealed record PaymentPageResponse(PagedList<PaymentResponse> Payments, decimal MoneyOutGbp, decimal MoneyInGbp);

/// <summary>The amount is positive when money goes out, negative when it comes in.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid SpendingAccountId,
    string AccountName,
    DateOnly PaymentDate,
    string Description,
    decimal AmountGbp,
    string? SourceCategory,
    string? ShopName,
    PaymentType Type,
    Guid? CategoryId,
    string? CategoryName,
    bool IsSetByHand,
    string? Note);
