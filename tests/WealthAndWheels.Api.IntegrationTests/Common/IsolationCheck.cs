using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.IntegrationTests.Common;

/// <summary>Every user-owned table needs this check.</summary>
public static class IsolationCheck
{
    /// <summary>Checks that another user can't read, change or delete a row. The owner must have exactly one.</summary>
    public static async Task ShouldBeIsolatedAsync<TEntity>(this SqlServerFixture database, string ownerId, string otherId)
        where TEntity : class, IUserOwned
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var owner = TestDbContext.Create(database.ConnectionString, new TestUser(ownerId));
        var row = await owner.Set<TEntity>().AsNoTracking().SingleAsync(cancellationToken);

        await using var other = TestDbContext.Create(database.ConnectionString, new TestUser(otherId));
        (await other.Set<TEntity>().AnyAsync(cancellationToken)).ShouldBeFalse();

        // Simulates the other user changing or deleting a row by its id, without reading it first.
        other.Update(row);
        await Should.ThrowAsync<InvalidOperationException>(() => other.SaveChangesAsync(cancellationToken));
        other.Entry(row).State = EntityState.Deleted;
        await Should.ThrowAsync<InvalidOperationException>(() => other.SaveChangesAsync(cancellationToken));
    }
}
