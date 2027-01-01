using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

public sealed class SpendingAccountConfiguration : IEntityTypeConfiguration<SpendingAccount>
{
    public void Configure(EntityTypeBuilder<SpendingAccount> builder)
    {
        builder.ToTable("SpendingAccounts", ExpensesGroup.Schema);
        builder.Property(account => account.FileFormat).HasConversion<string>().HasMaxLength(10);
        builder.Property(account => account.Name).HasMaxLength(100);
        builder.Property(account => account.Note).HasMaxLength(500);
        builder.Property(account => account.AccountType).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(account => new { account.UserId, account.Name }).IsUnique();
    }
}
