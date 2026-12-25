using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using WealthAndWheels.Api.Features.Auth.GetCurrentUser;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Auth;

public sealed class AuthEndpointsTests(SqlServerFixture database) : IAsyncLifetime
{
    private ApiFactory _factory = null!;
    private HttpClient _client = null!;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync()
    {
        _factory = new ApiFactory(database.GetConnectionString("WealthAndWheelsApiTests"));
        _client = _factory.CreateApiClient();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Login_Succeeds_AndMeReturnsTheSeededUser()
    {
        var login = await LoginAsync(ApiFactory.Alex.Email, ApiFactory.Password);
        login.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var me = await _client.GetFromJsonAsync<GetCurrentUserResponse>("/api/auth/me", CancellationToken);
        me.ShouldNotBeNull();
        me.Email.ShouldBe(ApiFactory.Alex.Email);
        me.DisplayName.ShouldBe(ApiFactory.Alex.DisplayName);
    }

    [Fact]
    public async Task Login_SetsAHostPrefixedStrictSecureHttpOnlyCookie()
    {
        var cookie = AuthCookie(await LoginAsync(ApiFactory.Alex.Email, ApiFactory.Password));

        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("secure", Case.Insensitive);
        cookie.ShouldContain("samesite=strict", Case.Insensitive);
        cookie.ShouldContain("path=/", Case.Insensitive);
        cookie.ShouldNotContain("domain=", Case.Insensitive);
    }

    [Fact]
    public async Task Login_Returns401_WithWrongPassword()
    {
        var login = await LoginAsync(ApiFactory.Alex.Email, "Wrong-Password-1");

        login.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Returns401_ForUnknownEmail()
    {
        var login = await LoginAsync("nobody@example.test", ApiFactory.Password);

        login.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Returns400_WhenFieldsAreMissing()
    {
        var login = await LoginAsync("", "");

        login.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_LocksTheAccount_AfterFiveFailures()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LoginAsync(ApiFactory.Sam.Email, "Wrong-Password-1");
        }

        // Even the right password is refused while the account is locked.
        var login = await LoginAsync(ApiFactory.Sam.Email, ApiFactory.Password);
        login.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_Returns401_WhenSignedOut()
    {
        var me = await _client.GetAsync("/api/auth/me", CancellationToken);

        me.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        await LoginAsync(ApiFactory.Alex.Email, ApiFactory.Password);

        var logout = await _client.PostAsync("/api/auth/logout", content: null, CancellationToken);
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var me = await _client.GetAsync("/api/auth/me", CancellationToken);
        me.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Health_IsAvailableWithoutSigningIn()
    {
        var health = await _client.GetAsync("/health", CancellationToken);

        health.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public void OnlyLoginAndHealthChecks_AreAnonymous_AndThereIsNoRegistration()
    {
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        var anonymousRoutes = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .Order()
            .ToList();

        anonymousRoutes.ShouldBe(["/alive", "/api/auth/login", "/health"]);
        endpoints.ShouldNotContain(endpoint => endpoint.RoutePattern.RawText!.Contains("register", StringComparison.OrdinalIgnoreCase));
    }

    private static string AuthCookie(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(cookie => cookie.StartsWith("__Host-wealth-and-wheels.auth=", StringComparison.Ordinal));

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email, password }, CancellationToken);
}
