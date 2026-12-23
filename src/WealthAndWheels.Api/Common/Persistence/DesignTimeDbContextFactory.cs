using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Common.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c> to build the model when adding migrations.
/// It never connects to a database, so the connection string is a placeholder.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=design-time-only")
            .Options;

        return new AppDbContext(options, new NoUser());
    }

    private sealed class NoUser : ICurrentUser
    {
        public string? UserId => null;
    }
}
