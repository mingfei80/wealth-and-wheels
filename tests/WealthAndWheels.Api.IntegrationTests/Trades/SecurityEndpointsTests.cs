using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.GetSecurities;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class SecurityEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private readonly HttpClient _alex = api.Alex;
    private readonly HttpClient _robin = api.Robin;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_ReturnsTheSecurity()
    {
        var response = await CreateAsync(_alex, new { name = " Acorn plc ", quoteCurrency = "GBP", ticker = "acn", isin = "gb00made0001" });

        var security = (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!;
        (security.Name, security.Ticker, security.Isin, security.QuoteCurrency).ShouldBe(("Acorn plc", "ACN", "GB00MADE0001", "GBP"));
    }

    [Theory]
    [InlineData("BIRCH PLC", null)]
    [InlineData("Another name", "GB00MADE0002")]
    public async Task Create_Returns400_WhenTheNameOrIsinExists(string name, string? isin)
    {
        await CreateAsync(_alex, new { name = "Birch plc", quoteCurrency = "GBP", isin = "GB00MADE0002" });

        var response = await CreateAsync(_alex, new { name, quoteCurrency = "GBP", isin });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("Birch plc already exists.");
    }

    [Theory]
    [InlineData("", "GBP", null)]
    [InlineData("Cedar plc", "pounds", null)]
    [InlineData("Cedar plc", "GBP", "TOO-SHORT")]
    public async Task Create_Returns400_WhenTheInputIsInvalid(string name, string quoteCurrency, string? isin) =>
        (await CreateAsync(_alex, new { name, quoteCurrency, isin })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task List_FindsByPartOfTheNameOrTicker()
    {
        await CreateAsync(_alex, new { name = "Dogwood Holdings", quoteCurrency = "GBP" });
        await CreateAsync(_alex, new { name = "Elm Group", quoteCurrency = "USD", ticker = "DOGW" });

        (await ListAsync(_alex, "dogw")).Select(security => security.Name).ShouldBe(["Dogwood Holdings", "Elm Group"]);
    }

    [Fact]
    public async Task AnotherUser_CannotSeeTheSecurity_AndCanAddTheirOwn()
    {
        await CreateAsync(_alex, new { name = "Fir plc", quoteCurrency = "GBP" });

        (await ListAsync(_robin, "Fir plc")).ShouldBeEmpty();
        (await CreateAsync(_robin, new { name = "Fir plc", quoteCurrency = "GBP" })).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, object request) =>
        client.PostAsJsonAsync("/api/trades/securities", request, CancellationToken);

    private static async Task<IReadOnlyList<SecurityResponse>> ListAsync(HttpClient client, string search) =>
        (await client.GetFromJsonAsync<PagedList<SecurityResponse>>(
            $"/api/trades/securities?search={Uri.EscapeDataString(search)}", CancellationToken))!.Items;
}
