using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class CompanyEventConfiguration : IEntityTypeConfiguration<CompanyEvent>
{
    public void Configure(EntityTypeBuilder<CompanyEvent> builder)
    {
        builder.ToTable("CompanyEvents", TradesGroup.Schema, table =>
        {
            table.HasCheckConstraint(
                "CK_CompanyEvents_SplitOrMergerHasShares",
                "[Type] NOT IN ('Split', 'Merger') OR ([SharesBefore] IS NOT NULL AND [SharesAfter] IS NOT NULL)");
            table.HasCheckConstraint("CK_CompanyEvents_SharesArePositive", "[SharesBefore] > 0 AND [SharesAfter] > 0 AND [Quantity] > 0");
            table.HasCheckConstraint(
                "CK_CompanyEvents_OnlyMergerHasNewSecurity",
                "([Type] = 'Merger' AND [NewSecurityId] IS NOT NULL) OR ([Type] <> 'Merger' AND [NewSecurityId] IS NULL)");
            table.HasCheckConstraint(
                "CK_CompanyEvents_OnlyBuyoutHasCash",
                "([Type] = 'Buyout' AND [CashAccountTransactionId] IS NOT NULL) OR ([Type] <> 'Buyout' AND [CashAccountTransactionId] IS NULL)");
        });

        builder.Property(companyEvent => companyEvent.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(companyEvent => companyEvent.SharesBefore).HasPrecision(28, 10);
        builder.Property(companyEvent => companyEvent.SharesAfter).HasPrecision(28, 10);
        builder.Property(companyEvent => companyEvent.Quantity).HasPrecision(28, 10);
        builder.Property(companyEvent => companyEvent.Note).HasMaxLength(500);

        builder.HasOne(companyEvent => companyEvent.Security).WithMany()
            .HasForeignKey(companyEvent => companyEvent.SecurityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(companyEvent => companyEvent.NewSecurity).WithMany()
            .HasForeignKey(companyEvent => companyEvent.NewSecurityId).OnDelete(DeleteBehavior.Restrict);

        // One-to-one, so a payment is used by one event at most.
        builder.HasOne(companyEvent => companyEvent.CashAccountTransaction).WithOne()
            .HasForeignKey<CompanyEvent>(companyEvent => companyEvent.CashAccountTransactionId).OnDelete(DeleteBehavior.Restrict);
    }
}
