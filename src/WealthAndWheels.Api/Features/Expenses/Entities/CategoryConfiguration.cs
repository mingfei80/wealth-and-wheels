using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", ExpensesGroup.Schema);
        builder.Property(category => category.Name).HasMaxLength(100);

        // Unique in all groups, so a name alone says which category is meant.
        builder.HasIndex(category => new { category.UserId, category.Name }).IsUnique();
    }
}
