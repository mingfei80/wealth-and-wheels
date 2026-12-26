using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatches", TradesGroup.Schema, table =>
            table.HasCheckConstraint("CK_ImportBatches_PeriodIsInOrder", "[PeriodStartDate] <= [PeriodEndDate]"));
        builder.Property(batch => batch.FileKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(batch => batch.FileHash).HasMaxLength(64);
        builder.HasOne<Account>().WithMany().HasForeignKey(batch => batch.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
