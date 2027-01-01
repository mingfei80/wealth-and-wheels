using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

public sealed class ShopRuleConfiguration : IEntityTypeConfiguration<ShopRule>
{
    public void Configure(EntityTypeBuilder<ShopRule> builder)
    {
        builder.ToTable("ShopRules", ExpensesGroup.Schema, table =>
        {
            table.HasCheckConstraint("CK_ShopRules_OnlySpendingHasCategory", "[CategoryId] IS NULL OR [Type] = 'Spending'");

            // An empty text would match every payment.
            table.HasCheckConstraint("CK_ShopRules_HasMatchText", "[MatchText] <> ''");
        });

        builder.Property(rule => rule.MatchText).HasMaxLength(100);
        builder.Property(rule => rule.ShopName).HasMaxLength(100);
        builder.Property(rule => rule.Type).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<Category>().WithMany()
            .HasForeignKey(rule => rule.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(rule => new { rule.UserId, rule.MatchText }).IsUnique();
    }
}
