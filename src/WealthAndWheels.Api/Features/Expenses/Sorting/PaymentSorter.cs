using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Sorting;

/// <summary>Sorts the saved payments again when a shop rule is added, changed or deleted. Use it inside <see cref="PaymentLock"/>.</summary>
public sealed class PaymentSorter(AppDbContext dbContext)
{
    /// <summary>Saves the changed rule and every payment that it sorts in another way, all together or not at all.</summary>
    public async Task SaveAndSortAsync(CancellationToken cancellationToken)
    {
        // Loading keeps the change that isn't saved yet, and Local leaves out a deleted rule.
        var rules = dbContext.Set<ShopRule>();
        await rules.LoadAsync(cancellationToken);
        var matcher = new ShopRuleMatcher(rules.Local);

        var payments = await dbContext.Set<Payment>().Where(payment => !payment.IsSetByHand).ToListAsync(cancellationToken);
        payments.ForEach(matcher.Sort);

        // Always update the same columns. SQL Server then reuses one plan, which saves thousands of payments three times faster.
        foreach (var entry in dbContext.ChangeTracker.Entries<Payment>().Where(entry => entry.State == EntityState.Modified))
        {
            entry.Property(payment => payment.ShopName).IsModified = true;
            entry.Property(payment => payment.Type).IsModified = true;
            entry.Property(payment => payment.CategoryId).IsModified = true;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
