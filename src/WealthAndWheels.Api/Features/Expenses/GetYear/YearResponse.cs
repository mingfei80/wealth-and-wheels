namespace WealthAndWheels.Api.Features.Expenses.GetYear;

/// <summary>The spending of one year by month. The categories add up to their group, and the groups and <c>ToSort</c> to the spending.</summary>
public sealed record YearResponse(
    int Year,
    int FirstYear,
    int LastYear,
    SpendingFigures Spending,
    decimal MoneyInGbp,
    IReadOnlyList<YearGroupResponse> Groups,
    SpendingFigures? ToSort);

public sealed record YearGroupResponse(string Name, SpendingFigures Figures, IReadOnlyList<YearCategoryResponse> Categories);

public sealed record YearCategoryResponse(string Name, SpendingFigures Figures);

/// <summary>
/// Always 12 amounts, January first. The average is for the months from the first payment to the last one,
/// so the months still to come don't lower it.
/// </summary>
public sealed record SpendingFigures(IReadOnlyList<decimal> MonthsGbp, decimal TotalGbp, decimal AverageGbp);
