using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class ApprovedSaleConfiguration : IEntityTypeConfiguration<ApprovedSale>
{
    public void Configure(EntityTypeBuilder<ApprovedSale> builder)
    {
        builder.ToTable("ApprovedSales", TradesGroup.Schema, table => table.HasCheckConstraint(
            "CK_ApprovedSales_HasOneSource",
            "([AccountTransactionId] IS NULL AND [CompanyEventId] IS NOT NULL) OR ([AccountTransactionId] IS NOT NULL AND [CompanyEventId] IS NULL)"));

        builder.Property(sale => sale.Quantity).HasPrecision(28, 10);

        builder.HasOne<Account>().WithMany().HasForeignKey(sale => sale.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(sale => sale.AccountTransaction).WithOne()
            .HasForeignKey<ApprovedSale>(sale => sale.AccountTransactionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(sale => sale.CompanyEvent).WithMany()
            .HasForeignKey(sale => sale.CompanyEventId).OnDelete(DeleteBehavior.Restrict);

        // A sale is approved once. The index on AccountTransactionId comes from its one-to-one link.
        builder.HasIndex(sale => new { sale.CompanyEventId, sale.AccountId }).IsUnique().HasFilter("[CompanyEventId] IS NOT NULL");
    }
}
