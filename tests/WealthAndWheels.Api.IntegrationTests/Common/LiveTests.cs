using System.Net;
using System.Net.Http.Json;

namespace WealthAndWheels.Api.IntegrationTests.Common;

public sealed class LiveTests(SqlServerFixture database) : IAsyncLifetime
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("live-");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await File.WriteAllTextAsync(
        Path.Combine(_folder.FullName, "appsettings.json"), """{ "AllowedHosts": "made-up.localhost" }""", CancellationToken);

    public ValueTask DisposeAsync()
    {
        _folder.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task LiveFolder_KeepsYouSignedInAfterARestart_AndItsSettingsAreUsed()
    {
        string cookie;
        await using (var factory = CreateFactory())
        {
            using var client = CreateClient(factory, "made-up.localhost");
            using var login = await client.PostAsJsonAsync(
                "/api/auth/login", new { ApiFactory.Alex.Email, ApiFactory.Password }, CancellationToken);
            login.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

            using var otherAddress = CreateClient(factory, "localhost");
            (await otherAddress.GetAsync("/", CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        await using var restarted = CreateFactory();
        using var sameBrowser = CreateClient(restarted, "made-up.localhost");
        sameBrowser.DefaultRequestHeaders.Add("Cookie", cookie);
        (await sameBrowser.GetAsync("/api/auth/me", CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private ApiFactory CreateFactory() =>
        new(database.GetConnectionString("LiveTests"), webPagesFolder: _folder.FullName, liveFolder: _folder.FullName);

    private static HttpClient CreateClient(ApiFactory factory, string host) => factory.CreateClient(new()
    {
        BaseAddress = new Uri($"https://{host}"),
        AllowAutoRedirect = false,
        HandleCookies = false,
    });
}
