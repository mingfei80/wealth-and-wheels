using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

public sealed class StatementImportConfiguration : IEntityTypeConfiguration<StatementImport>
{
    public void Configure(EntityTypeBuilder<StatementImport> builder)
    {
        builder.ToTable("StatementImports", ExpensesGroup.Schema, table =>
            table.HasCheckConstraint("CK_StatementImports_PeriodIsInOrder", "[PeriodStartDate] <= [PeriodEndDate]"));
        builder.Property(import => import.FileHash).HasMaxLength(64);
        builder.HasOne<SpendingAccount>().WithMany()
            .HasForeignKey(import => import.SpendingAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
