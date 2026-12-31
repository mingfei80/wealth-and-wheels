using Microsoft.Data.SqlClient;
using Respawn;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(WealthAndWheels.Api.IntegrationTests.Common.SqlServerFixture))]

namespace WealthAndWheels.Api.IntegrationTests.Common;

/// <summary>
/// One SQL Server container for the whole test run (needs Podman or Docker).
/// Each test resets the data with Respawn instead of recreating the database.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    /// <summary>Test classes that call <see cref="ResetAsync"/> join this collection, so they never run at the same time.</summary>
    public const string SharedDatabase = "Shared database";

    private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2025-latest";

    private readonly MsSqlContainer _container = new MsSqlBuilder(SqlServerImage).Build();
    private Respawner? _respawner;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        ConnectionString = GetConnectionString("WealthAndWheelsTests");

        await using var dbContext = TestDbContext.Create(ConnectionString, new TestUser(null));
        await dbContext.Database.EnsureCreatedAsync();

        await using var connection = await OpenConnectionAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions { DbAdapter = DbAdapter.SqlServer });
    }

    public async Task ResetAsync()
    {
        if (_respawner is null)
        {
            return;
        }

        await using var connection = await OpenConnectionAsync();
        await _respawner.ResetAsync(connection);
    }

    /// <summary>A connection string to another database on the same container (created on first use).</summary>
    public string GetConnectionString(string databaseName) =>
        new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = databaseName }.ConnectionString;

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    private async Task<SqlConnection> OpenConnectionAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }
}
