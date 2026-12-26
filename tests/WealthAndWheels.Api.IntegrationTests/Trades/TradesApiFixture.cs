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

    public async ValueTask InitializeAsync()
    {
        Alex = await _factory.CreateSignedInClientAsync(ApiFactory.Alex);
        Robin = await _factory.CreateSignedInClientAsync(ApiFactory.Robin);
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();
}
