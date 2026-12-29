using System.Net;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Uses made-up answers in the format of the real ones.</summary>
public sealed class YahooPriceProviderTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Quotes_AreInMajorUnits_AndOnlyTheOnesWithAPrice()
    {
        var provider = Create(_ => Prices(
            Price("ACME.L", "GBp", "127.05", "Acme plc"), Price("BIRCH", "USD", "343.76", null), Price("CEDAR.L", "GBp", "0", "Cedar plc"),
            """{"symbol":"ELM.L","response":[{"meta":{"currency":"GBP","symbol":"ELM.L"}}]}"""));

        var quotes = await provider.GetQuotesAsync(["ACME.L", "BIRCH", "CEDAR.L", "ELM.L", "NONE"], CancellationToken);

        quotes.Values.ShouldBe(
        [
            new Quote("ACME.L", "Acme plc", "Made-up exchange", 1.2705m, "GBP", new DateTimeOffset(2025, 1, 2, 3, 4, 5, TimeSpan.Zero)),
            new Quote("BIRCH", "BIRCH", "Made-up exchange", 343.76m, "USD", new DateTimeOffset(2025, 1, 2, 3, 4, 5, TimeSpan.Zero)),
        ]);
    }

    [Fact]
    public async Task Quotes_AreAskedInGroupsOf20()
    {
        var paths = new List<string>();
        var provider = Create(request =>
        {
            paths.Add(request.RequestUri!.Query);
            return Prices();
        });

        await provider.GetQuotesAsync([.. Enumerable.Range(1, 45).Select(number => $"T{number}")], CancellationToken);

        paths.Select(path => Uri.UnescapeDataString(path).Split("symbols=")[1].Split(',').Length).ShouldBe([20, 20, 5]);
    }

    [Fact]
    public async Task Quotes_AreEmpty_WhenNoTickerExists() =>
        (await Create(_ => new HttpResponseMessage(HttpStatusCode.NotFound)).GetQuotesAsync(["NONE"], CancellationToken)).ShouldBeEmpty();

    [Fact]
    public async Task Search_KeepsTheOrder_AndLeavesOutOtherThings()
    {
        var provider = Create(request => request.RequestUri!.AbsolutePath.Contains("search", StringComparison.Ordinal)
            ? Json("""{"quotes":[{"symbol":"FUND","quoteType":"MUTUALFUND"},{"symbol":"ACME-X","quoteType":"FUTURE"},{"symbol":"ACME.L","quoteType":"EQUITY"}]}""")
            : Prices(Price("ACME.L", "GBp", "100", "Acme plc"), Price("FUND", "GBP", "2", "Acme Fund")));

        (await provider.SearchAsync("Acme & Co", CancellationToken)).Select(quote => quote.Ticker).ShouldBe(["FUND", "ACME.L"]);
    }

    [Fact]
    public async Task Rates_AreWhatOneUnitIsWorthInPounds()
    {
        var provider = Create(_ => Prices(Price("GBPUSD=X", "USD", "1.25", null), Price("GBPSEK=X", "SEK", "12.8", null)));

        (await provider.GetRatesAsync(["USD", "SEK"], CancellationToken)).ShouldBe(
            [new DailyRate("USD", new DateOnly(2025, 1, 2), 0.8m), new DailyRate("SEK", new DateOnly(2025, 1, 2), 0.078125m)]);
    }

    [Fact]
    public async Task PastRates_AreTheMiddleOfEachDay_AndHaveTheLondonDate()
    {
        // Midnight in London on 10 January, on 1 July (summer time) and on a holiday without prices.
        var provider = Create(_ => Json(
            """{"chart":{"result":[{"timestamp":[1736467200,1751324400,1766620800],"indicators":{"quote":[{"high":[1.3,1.65,null],"low":[1.2,1.55,null]}]}}]}}"""));

        (await provider.GetPastRatesAsync("USD", new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), CancellationToken)).ShouldBe(
            [new DailyRate("USD", new DateOnly(2025, 1, 10), 0.8m), new DailyRate("USD", new DateOnly(2025, 7, 1), 0.625m)]);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    [InlineData(HttpStatusCode.OK, "<html>Something else</html>")]
    public async Task Throws_WhenTheAnswerCannotBeUsed(HttpStatusCode status, string content) =>
        await Should.ThrowAsync<PriceProviderException>(() =>
            Create(_ => Json(content, status)).GetQuotesAsync(["ACME.L"], CancellationToken));

    private static YahooPriceProvider Create(Func<HttpRequestMessage, HttpResponseMessage> answer) =>
        new(new HttpClient(new StubHandler(answer)) { BaseAddress = YahooPriceProvider.BaseAddress });

    private static HttpResponseMessage Prices(params string[] items) =>
        Json($$$"""{"spark":{"result":[{{{string.Join(',', items)}}}],"error":null}}""");

    private static string Price(string ticker, string currency, string price, string? name) =>
        $$"""
        {"symbol":"{{ticker}}","response":[{"meta":{"currency":"{{currency}}","symbol":"{{ticker}}","fullExchangeName":"Made-up exchange",
        "regularMarketTime":1735787045,"regularMarketPrice":{{price}}{{(name is null ? "" : $",\"longName\":\"{name}\"")}}},"timestamp":[1735787045]}]}
        """;

    private static HttpResponseMessage Json(string content, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(answer(request));
    }
}
