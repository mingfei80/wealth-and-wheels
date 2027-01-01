using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>The months from the first payment to the last one, of any type. Each month is written as its first day.</summary>
public sealed record PaymentMonths(DateOnly First, DateOnly Last)
{
    /// <summary>Without payments, it is only the current month.</summary>
    public static async Task<PaymentMonths> GetAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var dates = await dbContext.Set<Payment>()
            .GroupBy(_ => 1)
            .Select(all => new { First = all.Min(payment => payment.PaymentDate), Last = all.Max(payment => payment.PaymentDate) })
            .SingleOrDefaultAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new PaymentMonths(StartOfMonth(dates?.First ?? today), StartOfMonth(dates?.Last ?? today));
    }

    public static int Count(DateOnly from, DateOnly until) => ((until.Year - from.Year) * 12) + until.Month - from.Month;

    /// <summary>The month of this date, or the nearest one that has payments around it.</summary>
    public DateOnly Nearest(DateOnly date) => StartOfMonth(date < First ? First : date > Last ? Last : date);

    private static DateOnly StartOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
}
