using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses.GetSpendingAccounts;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>
/// One API, database and pair of signed-in users for a whole test class. The data isn't reset between
/// tests, so each test uses its own names.
/// </summary>
public sealed class ExpensesApiFixture : IAsyncLifetime
{
    private readonly string _connectionString;
    private readonly ApiFactory _factory;

    public ExpensesApiFixture(SqlServerFixture database)
    {
        _connectionString = database.GetConnectionString($"Expenses-{Guid.NewGuid():N}");
        _factory = new ApiFactory(_connectionString);
    }

    public HttpClient Alex { get; private set; } = null!;

    public HttpClient Robin { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Alex = await _factory.CreateSignedInClientAsync(ApiFactory.Alex);
        Robin = await _factory.CreateSignedInClientAsync(ApiFactory.Robin);
    }

    /// <summary>Adds an account and returns its id. Without a file format it is cash.</summary>
    public static async Task<Guid> AddAccountAsync(HttpClient client, string name, string? fileFormat)
    {
        await client.PostAsJsonAsync(
            "/api/expenses/accounts", new { name, accountType = fileFormat is null ? "Cash" : "Bank", fileFormat });
        var accounts = await client.GetFromJsonAsync<PagedList<SpendingAccountResponse>>("/api/expenses/accounts?pageSize=100");
        return accounts!.Items.Single(account => account.Name == name).Id;
    }

    /// <summary>The database as Alex sees it, for what has no endpoint yet.</summary>
    public async Task<TestDbContext> OpenDatabaseAsync()
    {
        await using var dbContext = TestDbContext.Create(_connectionString, new TestUser(null));
        var alex = await dbContext.Users.SingleAsync(user => user.Email == ApiFactory.Alex.Email);
        return TestDbContext.Create(_connectionString, new TestUser(alex.Id));
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();
}
