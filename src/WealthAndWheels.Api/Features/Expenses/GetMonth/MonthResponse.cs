namespace WealthAndWheels.Api.Features.Expenses.GetMonth;

/// <summary>
/// The spending of one month. Every level adds up to the level above, and the groups and <c>ToSort</c> to the total.
/// The usual amount is the average of up to 12 months before, and null if there are none.
/// </summary>
public sealed record MonthResponse(
    DateOnly Month,
    DateOnly FirstMonth,
    DateOnly LastMonth,
    decimal SpendingGbp,
    decimal? UsualGbp,
    int UsualMonthCount,
    decimal MoneyInGbp,
    IReadOnlyList<MonthGroupResponse> Groups,
    MonthCategoryResponse? ToSort);

public sealed record MonthGroupResponse(
    string Name, decimal AmountGbp, decimal? UsualGbp, IReadOnlyList<MonthCategoryResponse> Categories);

public sealed record MonthCategoryResponse(
    string Name, decimal AmountGbp, decimal? UsualGbp, IReadOnlyList<MonthShopResponse> Shops);

public sealed record MonthShopResponse(string Name, decimal AmountGbp, IReadOnlyList<MonthPaymentResponse> Payments);

public sealed record MonthPaymentResponse(
    Guid Id, DateOnly PaymentDate, string Description, decimal AmountGbp, string AccountName, string? Note);
