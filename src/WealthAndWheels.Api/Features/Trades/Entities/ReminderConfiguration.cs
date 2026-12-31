using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Trades.Entities;

public sealed class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
{
    public void Configure(EntityTypeBuilder<Reminder> builder)
    {
        builder.ToTable("Reminders", TradesGroup.Schema, table =>
            table.HasCheckConstraint("CK_Reminders_GuessHasDate", "[IsDateGuess] = 0 OR [DueDate] IS NOT NULL"));
        builder.Property(reminder => reminder.Text).HasMaxLength(500);
        builder.Property(reminder => reminder.Plan).HasConversion<string>().HasMaxLength(20);
        builder.Property(reminder => reminder.Comment).HasMaxLength(500);
        builder.HasOne(reminder => reminder.Security).WithMany()
            .HasForeignKey(reminder => reminder.SecurityId).OnDelete(DeleteBehavior.Restrict);
    }
}
