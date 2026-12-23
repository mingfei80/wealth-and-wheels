using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Identity;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Common.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : IdentityDbContext<AppUser>(options)
{
    /// <summary>Name of the query filter that scopes <see cref="IUserOwned"/> rows to the signed-in user.</summary>
    public const string UserOwnedFilter = "UserOwned";

    private static readonly MethodInfo _applyUserOwnedFilterMethod =
        typeof(AppDbContext).GetMethod(nameof(ApplyUserOwnedFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

    // Read per query by the filter, so each context instance sees its own user.
    // When nobody is signed in this is null, and the filter returns no rows.
    private string? CurrentUserId => currentUser.UserId;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money, prices, quantities and FX rates must never be truncated.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 6);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tables (users, roles, logins, tokens).
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Must run after every entity is registered: it only sees entity types already in the model.
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(IUserOwned).IsAssignableFrom(entityType.ClrType) && entityType.BaseType is null)
            {
                _applyUserOwnedFilterMethod.MakeGenericMethod(entityType.ClrType).Invoke(this, [builder]);
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampUserOwnedEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampUserOwnedEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyUserOwnedFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class, IUserOwned
    {
        modelBuilder.Entity<TEntity>(entity =>
        {
            entity.Property(e => e.UserId).HasMaxLength(450).IsRequired();
            entity.HasIndex(e => e.UserId);
            entity.HasQueryFilter(UserOwnedFilter, e => e.UserId == CurrentUserId);
        });
    }

    /// <summary>
    /// Sets the owner of new rows, and refuses to change or delete rows owned by someone else.
    /// </summary>
    private void StampUserOwnedEntities()
    {
        foreach (var entry in ChangeTracker.Entries<IUserOwned>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var userId = CurrentUserId
                ?? throw new InvalidOperationException("Cannot save user-owned data when nobody is signed in.");

            if (entry.State == EntityState.Added)
            {
                entry.Entity.UserId = userId;
                continue;
            }

            var ownerProperty = entry.Property(e => e.UserId);
            if (ownerProperty.OriginalValue != userId || ownerProperty.CurrentValue != userId)
            {
                throw new InvalidOperationException("Cannot change or delete data owned by another user.");
            }
        }
    }
}
