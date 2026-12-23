using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;

namespace WealthAndWheels.Api.IntegrationTests.Common;

/// <summary>
/// The real <see cref="AppDbContext"/> plus one test-only user-owned entity,
/// so isolation can be tested before any feature entities exist.
/// </summary>
public sealed class TestDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : AppDbContext(options, currentUser)
{
    public DbSet<TestNote> Notes => Set<TestNote>();

    public static TestDbContext Create(string connectionString, ICurrentUser currentUser)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
        return new TestDbContext(options, currentUser);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Register before base.OnModelCreating, which applies the user filter to entities already in the model.
        modelBuilder.Entity<TestNote>();
        base.OnModelCreating(modelBuilder);
    }
}

public sealed class TestNote : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

public sealed record TestUser(string? UserId) : ICurrentUser;
