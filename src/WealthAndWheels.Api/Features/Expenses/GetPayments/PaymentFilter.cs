namespace WealthAndWheels.Api.Features.Expenses.GetPayments;

/// <summary>Every filter is optional. Both dates are included. The search looks for a part of the description.</summary>
public sealed record PaymentFilter(
    Guid? SpendingAccountId = null, string? Search = null, DateOnly? FromDate = null, DateOnly? ToDate = null);
