using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetMonth;

/// <summary>
/// Shows the spending of one month by group, category and shop, next to a usual month. Any day of the month will do.
/// Without one, or outside the months with payments, it shows the nearest month.
/// </summary>
public sealed class GetMonthEndpoint : IEndpoint
{
    private const int UsualMonths = 12;

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup().MapGet("/month", HandleAsync).WithName("GetMonth");

    private static async Task<Ok<MonthResponse>> HandleAsync(
        DateOnly? month, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var months = await PaymentMonths.GetAsync(dbContext, cancellationToken);
        var start = months.Nearest(month ?? months.Last);
        var end = start.AddMonths(1);
        var usualStart = months.Nearest(start.AddMonths(-UsualMonths));
        var usualMonthCount = PaymentMonths.Count(usualStart, start);

        var spending = dbContext.Set<Payment>().AsNoTracking().Where(payment => payment.Type == PaymentType.Spending);
        var payments = await spending
            .Where(payment => payment.PaymentDate >= start && payment.PaymentDate < end)
            .OrderBy(payment => payment.PaymentDate).ThenBy(payment => payment.Id)
            .Select(payment => new
            {
                payment.CategoryId,
                Shop = payment.ShopName ?? payment.Description,
                Response = new MonthPaymentResponse(
                    payment.Id, payment.PaymentDate, payment.Description, payment.AmountGbp, payment.SpendingAccount.Name, payment.Note),
            })
            .ToListAsync(cancellationToken);
        var usualSums = await spending
            .Where(payment => payment.PaymentDate >= usualStart && payment.PaymentDate < start)
            .GroupBy(payment => payment.CategoryId)
            .Select(category => new { Id = category.Key, AmountGbp = category.Sum(payment => payment.AmountGbp) })
            .ToListAsync(cancellationToken);
        var moneyIn = await dbContext.Set<Payment>()
            .Where(payment => payment.Type == PaymentType.MoneyIn && payment.PaymentDate >= start && payment.PaymentDate < end)
            .SumAsync(payment => -payment.AmountGbp, cancellationToken);
        var categoryGroups = await dbContext.Set<CategoryGroup>().AsNoTracking().Include(group => group.Categories)
            .OrderBy(group => group.SortOrder).ToListAsync(cancellationToken);

        var groups = categoryGroups
            .Select(group => (group.Name, Categories: group.Categories.OrderBy(category => category.SortOrder)
                .Select(category => CreateCategory(category.Id, category.Name)).OfType<MonthCategoryResponse>().ToList()))
            .Where(group => group.Categories.Count > 0)
            .Select(group => new MonthGroupResponse(
                group.Name,
                group.Categories.Sum(category => category.AmountGbp),
                usualMonthCount == 0 ? null : group.Categories.Sum(category => category.UsualGbp),
                group.Categories))
            .ToList();

        return TypedResults.Ok(new MonthResponse(
            start, months.First, months.Last,
            payments.Sum(payment => payment.Response.AmountGbp),
            usualMonthCount == 0 ? null : usualSums.Sum(category => category.AmountGbp) / usualMonthCount,
            usualMonthCount, moneyIn, groups, CreateCategory(null, "To sort")));

        // Null if there is nothing to show: no payments this month, and none in a usual month.
        MonthCategoryResponse? CreateCategory(Guid? id, string name)
        {
            var shops = payments.Where(payment => payment.CategoryId == id)
                .GroupBy(payment => payment.Shop, payment => payment.Response, StringComparer.OrdinalIgnoreCase)
                .Select(shop => new MonthShopResponse(shop.Key, shop.Sum(payment => payment.AmountGbp), [.. shop]))
                .OrderByDescending(shop => shop.AmountGbp).ThenBy(shop => shop.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var usualSum = usualSums.SingleOrDefault(category => category.Id == id)?.AmountGbp ?? 0;
            return shops.Count == 0 && usualSum == 0 ? null : new MonthCategoryResponse(
                name, shops.Sum(shop => shop.AmountGbp), usualMonthCount == 0 ? null : usualSum / usualMonthCount, shops);
        }
    }
}
