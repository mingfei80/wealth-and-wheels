using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class BrokerConfiguration : IEntityTypeConfiguration<Broker>
{
    public void Configure(EntityTypeBuilder<Broker> builder)
    {
        builder.ToTable("Brokers", TradesGroup.Schema);
        builder.Property(broker => broker.Code).HasMaxLength(10);
        builder.Property(broker => broker.Name).HasMaxLength(100);
        builder.HasIndex(broker => new { broker.UserId, broker.Code }).IsUnique();
        builder.HasMany(broker => broker.Accounts).WithOne()
            .HasForeignKey(account => account.BrokerId).OnDelete(DeleteBehavior.Restrict);
    }
}
