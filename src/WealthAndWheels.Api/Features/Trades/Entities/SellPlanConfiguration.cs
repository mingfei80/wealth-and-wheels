using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class SellPlanConfiguration : IEntityTypeConfiguration<SellPlan>
{
    public void Configure(EntityTypeBuilder<SellPlan> builder)
    {
        builder.ToTable("SellPlans", TradesGroup.Schema, table =>
            table.HasCheckConstraint("CK_SellPlans_TargetPriceIsPositive", "[TargetPrice] > 0"));
        builder.Property(plan => plan.TargetPrice).HasPrecision(28, 10);
        builder.Property(plan => plan.Currency).HasMaxLength(3);
        builder.HasOne<Account>().WithMany().HasForeignKey(plan => plan.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Security>().WithMany().HasForeignKey(plan => plan.SecurityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(plan => new { plan.AccountId, plan.SecurityId }).IsUnique();
    }
}
