using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts", TradesGroup.Schema);
        builder.Property(account => account.Code).HasMaxLength(10);
        builder.Property(account => account.Name).HasMaxLength(100);
        builder.Property(account => account.Note).HasMaxLength(500);
        builder.Property(account => account.AccountType).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(account => new { account.UserId, account.Code }).IsUnique();
    }
}
