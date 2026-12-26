using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class SecurityAliasConfiguration : IEntityTypeConfiguration<SecurityAlias>
{
    public void Configure(EntityTypeBuilder<SecurityAlias> builder)
    {
        builder.ToTable("SecurityAliases", TradesGroup.Schema);
        builder.Property(alias => alias.Name).HasMaxLength(200);
        builder.HasOne<Broker>().WithMany().HasForeignKey(alias => alias.BrokerId).OnDelete(DeleteBehavior.Restrict);

        // A broker's name for a company means one security.
        builder.HasIndex(alias => new { alias.BrokerId, alias.Name }).IsUnique();
    }
}
