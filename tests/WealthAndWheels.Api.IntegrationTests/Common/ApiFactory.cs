using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.IntegrationTests.Common;

/// <summary>
/// Hosts the real API in memory against its own database on the test container.
/// Startup applies the real migrations and seeds the made-up accounts below.
/// With a folder of web pages it runs as it does live, outside development.
/// </summary>
public sealed class ApiFactory(string connectionString, string? webPagesFolder = null, string? liveFolder = null) : WebApplicationFactory<Program>
{
    public const string Password = "Correct-Horse-42";

    /// <summary>A normal household account.</summary>
    public static readonly TestAccount Alex = new("alex@example.test", "Alex");

    /// <summary>Only the lockout test uses this account, because it gets locked.</summary>
    public static readonly TestAccount Sam = new("sam@example.test", "Sam");

    /// <summary>A second normal account, to test that users can't reach each other's data.</summary>
    public static readonly TestAccount Robin = new("robin@example.test", "Robin");

    public FakePriceProvider Prices { get; } = new();

    public async Task<HttpClient> CreateSignedInClientAsync(TestAccount account)
    {
        var client = CreateApiClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { account.Email, Password });
        login.EnsureSuccessStatusCode();
        return client;
    }

    public HttpClient CreateApiClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            // The auth cookie is Secure, so the client must use https to send it back.
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(webPagesFolder is null ? "Development" : "Production");
        if (webPagesFolder is not null)
        {
            builder.UseWebRoot(webPagesFolder);
        }

        builder.UseSetting("ConnectionStrings:wealthdb", connectionString);
        builder.UseSetting("Database:AutoMigrate", "true");
        builder.UseSetting("LiveFolder", liveFolder);
        builder.ConfigureTestServices(services => services.AddSingleton<IPriceProvider>(Prices));

        TestAccount[] accounts = [Alex, Sam, Robin];
        for (var i = 0; i < accounts.Length; i++)
        {
            builder.UseSetting($"Seed:Users:{i}:Email", accounts[i].Email);
            builder.UseSetting($"Seed:Users:{i}:Password", Password);
            builder.UseSetting($"Seed:Users:{i}:DisplayName", accounts[i].DisplayName);
        }
    }
}

public sealed record TestAccount(string Email, string DisplayName);
