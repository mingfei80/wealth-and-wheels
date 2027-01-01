using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetYear;

/// <summary>
/// Shows the spending of one year by group, category and month. Without a year, or outside the years with payments,
/// it shows the nearest year.
/// </summary>
public sealed class GetYearEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup().MapGet("/year", HandleAsync).WithName("GetYear");

    private static async Task<Ok<YearResponse>> HandleAsync(
        int? year, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var months = await PaymentMonths.GetAsync(dbContext, cancellationToken);
        var shownYear = Math.Clamp(year ?? months.Last.Year, months.First.Year, months.Last.Year);
        var (start, end) = (new DateOnly(shownYear, 1, 1), new DateOnly(shownYear, 12, 31));
        var monthCount = PaymentMonths.Count(months.Nearest(start), months.Nearest(end)) + 1;

        var sums = await dbContext.Set<Payment>()
            .Where(payment => payment.PaymentDate >= start && payment.PaymentDate <= end
                && (payment.Type == PaymentType.Spending || payment.Type == PaymentType.MoneyIn))
            .GroupBy(payment => new { payment.Type, payment.CategoryId, payment.PaymentDate.Month })
            .Select(part => new { part.Key.Type, part.Key.CategoryId, part.Key.Month, AmountGbp = part.Sum(payment => payment.AmountGbp) })
            .ToListAsync(cancellationToken);
        var spending = sums.Where(sum => sum.Type == PaymentType.Spending).ToLookup(sum => sum.CategoryId, sum => (sum.Month, sum.AmountGbp));
        var categoryGroups = await dbContext.Set<CategoryGroup>().AsNoTracking().Include(group => group.Categories)
            .OrderBy(group => group.SortOrder).ToListAsync(cancellationToken);

        var groups = categoryGroups
            .Select(group => (group.Name, Categories: group.Categories.Where(category => spending.Contains(category.Id))
                .OrderBy(category => category.SortOrder).ToList()))
            .Where(group => group.Categories.Count > 0)
            .Select(group => new YearGroupResponse(
                group.Name,
                CreateFigures(group.Categories.SelectMany(category => spending[category.Id])),
                [.. group.Categories.Select(category => new YearCategoryResponse(category.Name, CreateFigures(spending[category.Id])))]))
            .ToList();

        return TypedResults.Ok(new YearResponse(
            shownYear, months.First.Year, months.Last.Year,
            CreateFigures(spending.SelectMany(category => category)),
            sums.Where(sum => sum.Type == PaymentType.MoneyIn).Sum(sum => -sum.AmountGbp),
            groups,
            spending.Contains(null) ? CreateFigures(spending[null]) : null));

        SpendingFigures CreateFigures(IEnumerable<(int Month, decimal AmountGbp)> amounts)
        {
            var byMonth = new decimal[12];
            foreach (var (month, amountGbp) in amounts)
            {
                byMonth[month - 1] += amountGbp;
            }

            return new SpendingFigures(byMonth, byMonth.Sum(), byMonth.Sum() / monthCount);
        }
    }
}
