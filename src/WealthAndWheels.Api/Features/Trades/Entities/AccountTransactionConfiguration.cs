using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class AccountTransactionConfiguration : IEntityTypeConfiguration<AccountTransaction>
{
    public void Configure(EntityTypeBuilder<AccountTransaction> builder)
    {
        builder.ToTable("AccountTransactions", TradesGroup.Schema, table =>
        {
            table.HasCheckConstraint(
                "CK_AccountTransactions_TradeHasSecurityAndQuantity",
                "[Type] NOT IN ('Buy', 'Sell') OR ([SecurityId] IS NOT NULL AND [Quantity] IS NOT NULL)");
            table.HasCheckConstraint("CK_AccountTransactions_QuantityIsPositive", "[Quantity] > 0");
            table.HasCheckConstraint("CK_AccountTransactions_FeesAreNotNegative", "[FeesGbp] >= 0");
            table.HasCheckConstraint(
                "CK_AccountTransactions_PriceHasCurrency", "[UnitPrice] IS NULL OR [PriceCurrency] IS NOT NULL");
        });

        builder.Property(transaction => transaction.Type).HasConversion<string>().HasMaxLength(20);

        // One broker exports 10 decimal places.
        builder.Property(transaction => transaction.Quantity).HasPrecision(28, 10);
        builder.Property(transaction => transaction.UnitPrice).HasPrecision(28, 10);
        builder.Property(transaction => transaction.DisplayPriceUsd).HasPrecision(28, 10);
        builder.Property(transaction => transaction.FxRateToGbp).HasPrecision(28, 10);

        builder.Property(transaction => transaction.PriceCurrency).HasMaxLength(3);
        builder.Property(transaction => transaction.SourceReference).HasMaxLength(100);
        builder.Property(transaction => transaction.RowHash).HasMaxLength(64);
        builder.Property(transaction => transaction.Note).HasMaxLength(500);

        builder.HasOne(transaction => transaction.Account).WithMany()
            .HasForeignKey(transaction => transaction.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(transaction => transaction.Security).WithMany()
            .HasForeignKey(transaction => transaction.SecurityId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ImportBatch>().WithMany()
            .HasForeignKey(transaction => transaction.ImportBatchId).OnDelete(DeleteBehavior.Restrict);

        // Not unique: two genuine rows can be identical, so the import counts repeats instead.
        builder.HasIndex(transaction => new { transaction.AccountId, transaction.SourceReference });
        builder.HasIndex(transaction => new { transaction.AccountId, transaction.RowHash });
    }
}
