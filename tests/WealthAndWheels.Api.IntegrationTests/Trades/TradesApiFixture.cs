using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.GetBrokers;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>
/// One API, database and pair of signed-in users for a whole test class. The data isn't reset between
/// tests, so each test uses its own codes.
/// </summary>
public sealed class TradesApiFixture(SqlServerFixture database) : IAsyncLifetime
{
    private readonly ApiFactory _factory = new(database.GetConnectionString($"Trades-{Guid.NewGuid():N}"));

    public HttpClient Alex { get; private set; } = null!;

    public HttpClient Robin { get; private set; } = null!;

    public FakePriceProvider Prices => _factory.Prices;

    public async ValueTask InitializeAsync()
    {
        Alex = await _factory.CreateSignedInClientAsync(ApiFactory.Alex);
        Robin = await _factory.CreateSignedInClientAsync(ApiFactory.Robin);
    }

    /// <summary>The id of the account with this code. Adds the made-up broker and account when they don't exist.</summary>
    public static async Task<Guid> GetOrAddAccountAsync(HttpClient client, string brokerCode, string accountCode)
    {
        await client.PostAsJsonAsync("/api/trades/brokers", new { code = brokerCode, name = "Made-up broker" });
        var brokerId = (await GetBrokerAsync()).Id;
        await client.PostAsJsonAsync(
            "/api/trades/accounts", new { brokerId, code = accountCode, name = "Made-up account", accountType = "Isa" });
        return (await GetBrokerAsync()).Accounts.Single(account => account.Code == accountCode).Id;

        async Task<BrokerResponse> GetBrokerAsync() =>
            (await client.GetFromJsonAsync<PagedList<BrokerResponse>>("/api/trades/brokers?pageSize=100"))!
                .Items.Single(broker => broker.Code == brokerCode);
    }

    /// <summary>For data that no endpoint can create yet.</summary>
    public async Task ExecuteSqlAsync(FormattableString sql)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlAsync(sql);
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();
}
