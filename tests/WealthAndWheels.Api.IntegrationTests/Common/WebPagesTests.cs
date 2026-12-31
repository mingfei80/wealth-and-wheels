using System.Net;

namespace WealthAndWheels.Api.IntegrationTests.Common;

public sealed class WebPagesTests(SqlServerFixture database) : IAsyncLifetime
{
    private const string Page = "<!doctype html><title>Made-up page</title>";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("web-pages-");
    private ApiFactory _factory = null!;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await File.WriteAllTextAsync(Path.Combine(_folder.FullName, "index.html"), Page, CancellationToken);
        _folder.CreateSubdirectory("assets");
        await File.WriteAllTextAsync(Path.Combine(_folder.FullName, "assets", "index-abc123.js"), "// Made-up script", CancellationToken);
        _factory = new ApiFactory(database.GetConnectionString("WebPagesTests"), _folder.FullName);
    }

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        _folder.Delete(recursive: true);
    }

    [Fact]
    public async Task Pages_OpenWithoutSigningIn_AndTheApiStillRequiresIt()
    {
        using var client = _factory.CreateApiClient();

        foreach (var address in new[] { "/", "/index.html", "/login", "/trades/current" })
        {
            using var page = await client.GetAsync(address, CancellationToken);
            page.StatusCode.ShouldBe(HttpStatusCode.OK, address);
            page.Content.Headers.ContentType?.MediaType.ShouldBe("text/html", address);
            page.Headers.CacheControl?.NoCache.ShouldBe(true, address);
            (await page.Content.ReadAsStringAsync(CancellationToken)).ShouldBe(Page, address);
        }

        using var script = await client.GetAsync("/assets/index-abc123.js", CancellationToken);
        script.StatusCode.ShouldBe(HttpStatusCode.OK);
        script.Headers.CacheControl?.MaxAge.ShouldBe(TimeSpan.FromDays(365));

        foreach (var address in new[] { "/api/auth/me", "/api/trades/current", "/api", "/api/unknown" })
        {
            (await client.GetAsync(address, CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized, address);
        }
    }

    [Fact]
    public async Task Api_AnswersAndNeverSendsAPage_WhenSignedIn()
    {
        using var client = await _factory.CreateSignedInClientAsync(ApiFactory.Alex);

        (await client.GetStringAsync("/api/auth/me", CancellationToken)).ShouldContain(ApiFactory.Alex.Email);
        (await client.GetAsync("/api/unknown", CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/assets/old-script.js", CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
