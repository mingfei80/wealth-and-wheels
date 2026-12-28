using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class YearLockConfiguration : IEntityTypeConfiguration<YearLock>
{
    public void Configure(EntityTypeBuilder<YearLock> builder)
    {
        builder.ToTable("YearLocks", TradesGroup.Schema);
        builder.HasIndex(yearLock => new { yearLock.UserId, yearLock.Year }).IsUnique();
    }
}
