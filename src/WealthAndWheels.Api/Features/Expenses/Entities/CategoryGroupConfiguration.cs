using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

public sealed class CategoryGroupConfiguration : IEntityTypeConfiguration<CategoryGroup>
{
    public void Configure(EntityTypeBuilder<CategoryGroup> builder)
    {
        builder.ToTable("CategoryGroups", ExpensesGroup.Schema);
        builder.Property(group => group.Name).HasMaxLength(100);
        builder.HasIndex(group => new { group.UserId, group.Name }).IsUnique();
        builder.HasMany(group => group.Categories).WithOne()
            .HasForeignKey(category => category.CategoryGroupId).OnDelete(DeleteBehavior.Restrict);
    }
}
