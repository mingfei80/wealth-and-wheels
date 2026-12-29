using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetCurrent;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.SavePrices;
using WealthAndWheels.Api.Features.Trades.SuggestTickers;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account and tickers, because the data isn't reset between tests.</summary>
public sealed class PriceEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refresh_SavesThePrice_AndAsksAgainOnlyAfter15Minutes()
    {
        var (accountId, id) = await AddHoldingAsync("P1", "ALD.L");
        api.Prices.AddQuote("ALD.L", 3);

        await RefreshAsync();
        api.Prices.AddQuote("ALD.L", 4);
        await RefreshAsync();
        (await GetPriceAsync(accountId))!.Price.ShouldBe(3);

        await api.ExecuteSqlAsync($"UPDATE trades.SecurityPrices SET CheckedAt = DATEADD(minute, -16, CheckedAt) WHERE SecurityId = {id}");
        await RefreshAsync();

        var price = (await GetPriceAsync(accountId))!;
        (price.Price, price.Currency, price.Source, price.IsOld).ShouldBe((4, "GBP", PriceSource.Live, false));
        api.Prices.Asked.Count(ticker => ticker == "ALD.L").ShouldBe(2);
    }

    [Fact]
    public async Task Refresh_DoesNotUseThePriceOfAnotherCompany()
    {
        var (accountId, _) = await AddHoldingAsync("P2", "BEE");
        api.Prices.AddQuote("BEE", 3, "USD");

        await RefreshAsync();

        (await GetPriceAsync(accountId)).ShouldBeNull();
    }

    [Fact]
    public async Task Ticker_IsSavedWithItsPriceAndCurrency()
    {
        var (accountId, id) = await AddHoldingAsync("P3");
        api.Prices.AddQuote("CED", 10, "USD");
        api.Prices.RatesToGbp["USD"] = 0.8m;

        (await SaveAsync(new { securityId = id, ticker = "ced" })).ShouldBeEmpty();
        await RefreshAsync();

        var holding = await GetHoldingAsync(accountId);
        (holding.Ticker, holding.QuoteCurrency, holding.Price!.Price, holding.Figures.ValueGbp).ShouldBe(("CED", "USD", 10, 80));
    }

    [Fact]
    public async Task UnknownTicker_ChangesNothing_ButTheOthersAreSaved()
    {
        var (accountId, id) = await AddHoldingAsync("P4", "DOG.L");
        var (otherAccountId, otherId) = await AddHoldingAsync("P5");

        (await SaveAsync(new { securityId = id, ticker = "NONE" }, new { securityId = otherId, price = 2.5, currency = "GBP" })).ShouldBe([id]);

        (await GetHoldingAsync(accountId)).Ticker.ShouldBe("DOG.L");
        (await GetPriceAsync(otherAccountId))!.Price.ShouldBe(2.5m);
    }

    [Fact]
    public async Task TypedInPrice_StaysUntilATickerIsChosen()
    {
        var (accountId, id) = await AddHoldingAsync("P6", "ELM.L");
        api.Prices.AddQuote("ELM.L", 9);

        await SaveAsync(new { securityId = id, price = 2, currency = "GBP" });
        await RefreshAsync();
        var typed = (await GetPriceAsync(accountId))!;
        (typed.Price, typed.Source).ShouldBe((2, PriceSource.TypedIn));

        await SaveAsync(new { securityId = id, ticker = "ELM.L" });
        (await GetPriceAsync(accountId))!.Price.ShouldBe(9);
    }

    [Fact]
    public async Task OldPrice_IsKeptAndMarked_WhenThereIsNoNewOne()
    {
        var (accountId, id) = await AddHoldingAsync("P7", "FIR.L");
        api.Prices.AddQuote("FIR.L", 3);
        await RefreshAsync();
        api.Prices.Quotes.Remove("FIR.L");

        await api.ExecuteSqlAsync($"UPDATE trades.SecurityPrices SET CheckedAt = DATEADD(day, -8, CheckedAt), QuotedAt = DATEADD(day, -8, QuotedAt) WHERE SecurityId = {id}");
        await RefreshAsync();

        var price = (await GetPriceAsync(accountId))!;
        (price.Price, price.IsOld).ShouldBe((3, true));
    }

    [Fact]
    public async Task ProviderIsDown_Returns502_ButAPriceCanStillBeTypedIn()
    {
        var (accountId, id) = await AddHoldingAsync("P8", "GUM.L");
        api.Prices.IsDown = true;
        try
        {
            (await api.Alex.PostAsync(new Uri("/api/trades/prices/refresh", UriKind.Relative), null, CancellationToken))
                .StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        }
        finally
        {
            api.Prices.IsDown = false;
        }

        await SaveAsync(new { securityId = id, price = 7, currency = "GBP" });
        (await GetPriceAsync(accountId))!.Price.ShouldBe(7);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("ACM.L", 3, "GBP")]
    [InlineData("ACM L", null, null)]
    [InlineData(null, 0, "GBP")]
    [InlineData(null, 3, null)]
    public async Task Save_Returns400_WhenTheInputIsInvalid(string? ticker, int? price, string? currency) =>
        (await PutAsync(api.Alex, new { securityId = Guid.NewGuid(), ticker, price, currency })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task Tickers_AreSuggested()
    {
        var (_, id) = await AddHoldingAsync("P9");
        api.Prices.AddQuote("P9.L", 1, name: "Company P9");
        api.Prices.Searches["P9"] = ["P9.L"];
        api.Prices.Searches["Company P9"] = ["P9.L"];

        (await api.Alex.GetFromJsonAsync<List<TickerSuggestion>>($"/api/trades/securities/{id}/tickers", CancellationToken))!
            .ShouldHaveSingleItem().Ticker.ShouldBe("P9.L");
    }

    [Fact]
    public async Task AnotherUser_CannotSetPrices_OrSeeSuggestions()
    {
        var (accountId, id) = await AddHoldingAsync("P10", "HAZ.L");

        (await PutAsync(api.Robin, new { securityId = id, price = 1, currency = "GBP" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await api.Robin.GetAsync(new Uri($"/api/trades/securities/{id}/tickers", UriKind.Relative), CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetPriceAsync(accountId)).ShouldBeNull();
    }

    /// <summary>Ten shares of "Company {code}".</summary>
    private async Task<(Guid AccountId, Guid SecurityId)> AddHoldingAsync(string accountCode, string? ticker = null)
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
        var response = await api.Alex.PostAsJsonAsync(
            "/api/trades/securities", new { name = $"Company {accountCode}", quoteCurrency = "GBP", ticker }, CancellationToken);
        var securityId = (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
        (await api.Alex.PostAsJsonAsync(
            "/api/trades/transactions",
            new { accountId, securityId, type = "Buy", tradeDate = "2025-01-02", quantity = 10, amountGbp = 50 },
            CancellationToken)).EnsureSuccessStatusCode();
        return (accountId, securityId);
    }

    private async Task RefreshAsync() =>
        (await api.Alex.PostAsync(new Uri("/api/trades/prices/refresh", UriKind.Relative), null, CancellationToken)).EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, params object[] prices) =>
        client.PutAsJsonAsync("/api/trades/prices", new { prices }, CancellationToken);

    private async Task<IReadOnlyList<Guid>> SaveAsync(params object[] prices) =>
        (await (await PutAsync(api.Alex, prices)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<SavePricesResponse>(CancellationToken))!.UnknownTickers;

    private async Task<CurrentPriceResponse?> GetPriceAsync(Guid accountId) => (await GetHoldingAsync(accountId)).Price;

    private async Task<CurrentHoldingResponse> GetHoldingAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<CurrentResponse>($"/api/trades/current?accountId={accountId}", CancellationToken))!
            .Groups.Items.ShouldHaveSingleItem().Holdings.ShouldHaveSingleItem();
}
