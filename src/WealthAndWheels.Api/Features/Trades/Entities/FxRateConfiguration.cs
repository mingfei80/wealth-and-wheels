using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class FxRateConfiguration : IEntityTypeConfiguration<FxRate>
{
    public void Configure(EntityTypeBuilder<FxRate> builder)
    {
        builder.ToTable("FxRates", TradesGroup.Schema, table =>
            table.HasCheckConstraint("CK_FxRates_RateIsPositive", "[RateToGbp] > 0"));
        builder.Property(rate => rate.Currency).HasMaxLength(3);
        builder.Property(rate => rate.RateToGbp).HasPrecision(28, 10);
        builder.HasIndex(rate => new { rate.Currency, rate.RateDate }).IsUnique();
    }
}
