using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", ExpensesGroup.Schema, table =>
        {
            table.HasCheckConstraint(
                "CK_Payments_ImportedHasReferenceOrHash",
                "[StatementImportId] IS NULL OR [SourceReference] IS NOT NULL OR [RowHash] IS NOT NULL");
            table.HasCheckConstraint("CK_Payments_OnlySpendingHasCategory", "[CategoryId] IS NULL OR [Type] = 'Spending'");
        });

        builder.Property(payment => payment.Description).HasMaxLength(500);
        builder.Property(payment => payment.ShopName).HasMaxLength(100);
        builder.Property(payment => payment.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(payment => payment.Note).HasMaxLength(500);
        builder.Property(payment => payment.SourceCategory).HasMaxLength(100);
        builder.Property(payment => payment.SourceReference).HasMaxLength(100);
        builder.Property(payment => payment.RowHash).HasMaxLength(64);

        builder.HasOne(payment => payment.SpendingAccount).WithMany()
            .HasForeignKey(payment => payment.SpendingAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StatementImport>().WithMany()
            .HasForeignKey(payment => payment.StatementImportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(payment => payment.Category).WithMany()
            .HasForeignKey(payment => payment.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(payment => new { payment.SpendingAccountId, payment.SourceReference })
            .IsUnique().HasFilter("[SourceReference] IS NOT NULL");

        // Not unique: two genuine rows can be identical, so the import counts repeats instead.
        builder.HasIndex(payment => new { payment.SpendingAccountId, payment.RowHash });
    }
}
