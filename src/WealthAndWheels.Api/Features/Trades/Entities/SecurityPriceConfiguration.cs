using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class SecurityPriceConfiguration : IEntityTypeConfiguration<SecurityPrice>
{
    public void Configure(EntityTypeBuilder<SecurityPrice> builder)
    {
        builder.ToTable("SecurityPrices", TradesGroup.Schema, table =>
            table.HasCheckConstraint("CK_SecurityPrices_PriceIsPositive", "[Price] > 0"));
        builder.Property(price => price.Price).HasPrecision(28, 10);
        builder.Property(price => price.Currency).HasMaxLength(3);
        builder.Property(price => price.Source).HasConversion<string>().HasMaxLength(20);

        // One-to-one, so a company has one price.
        builder.HasOne<Security>().WithOne().HasForeignKey<SecurityPrice>(price => price.SecurityId).OnDelete(DeleteBehavior.Restrict);
    }
}
