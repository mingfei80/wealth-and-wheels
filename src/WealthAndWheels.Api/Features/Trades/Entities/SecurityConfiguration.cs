using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class SecurityConfiguration : IEntityTypeConfiguration<Security>
{
    public void Configure(EntityTypeBuilder<Security> builder)
    {
        builder.ToTable("Securities", TradesGroup.Schema);
        builder.Property(security => security.Name).HasMaxLength(200);
        builder.Property(security => security.Ticker).HasMaxLength(20);
        builder.Property(security => security.Isin).HasMaxLength(12);
        builder.Property(security => security.QuoteCurrency).HasMaxLength(3);
        builder.HasMany(security => security.Aliases).WithOne()
            .HasForeignKey(alias => alias.SecurityId).OnDelete(DeleteBehavior.Restrict);
    }
}
