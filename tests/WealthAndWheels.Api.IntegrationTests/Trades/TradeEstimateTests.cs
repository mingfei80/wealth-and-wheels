using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.GetCurrent;
using WealthAndWheels.Api.Features.Trades.GetHistory;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.GetSummary;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>The market rate is always 0.8 pounds for a dollar. Each test uses its own account.</summary>
public sealed class TradeEstimateTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ChargeInsideTheRate_IsEstimated_AndDividedLikeTheCost()
    {
        var (accountId, _) = await AddTradesAsync("T2", "E1");

        // Bought for 1000 dollars, a penny a dollar above the market. Half is sold for 600 dollars, a penny below it.
        (await GetCurrentAsync(accountId)).Total.HiddenChargesGbp.ShouldBe(5);
        var history = await GetHistoryAsync(accountId);
        (history.Total.HiddenChargesGbp, history.Total.ChargesGbp).ShouldBe((11, 0));
        history.Groups.Items.Single().Sales.Single().Lines.Select(line => line.Estimate!.HiddenChargesGbp).ShouldBe([5, 6]);
    }

    [Fact]
    public async Task Summary_HasTheEstimate_InTheYearOfTheTrade()
    {
        var (accountId, _) = await AddTradesAsync("T2", "E6", buyDate: "2024-06-03");

        var summary = await api.Alex.GetFromJsonAsync<SummaryResponse>($"/api/trades/summary?accountId={accountId}", CancellationToken);

        // The buy is half sold, but its charge was paid in 2024.
        summary!.Years.Select(year => (year.Year, year.Figures.HiddenChargesGbp)).ShouldBe([(2025, 6), (2024, 10)]);
    }

    [Fact]
    public async Task OtherBrokers_ListTheirCharges_SoNothingIsEstimated()
    {
        var (accountId, _) = await AddTradesAsync("T1", "E2");

        (await GetHistoryAsync(accountId)).Total.HiddenChargesGbp.ShouldBe(0);
    }

    [Fact]
    public async Task Estimate_IsNeverBelowZero()
    {
        var (accountId, id) = await AddTradesAsync("T2", "E3");
        await AddUsdTradeAsync(accountId, id, "Buy", "2025-01-06", 10, 100, 0.79m);
        await RefreshAsync();

        (await GetCurrentAsync(accountId)).Total.HiddenChargesGbp.ShouldBe(5);
    }

    [Fact]
    public async Task PriceInPounds_IsAlsoShownInTheShareCurrency()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "E4");
        var id = await AddCompanyAsync("Company E4");
        var unitPrice = new { amount = 80, unit = "Pounds" };
        await AddAsync(new { accountId, securityId = id, type = "Buy", tradeDate = "2025-01-02", quantity = 1, unitPrice, amountGbp = 80 });
        await AddAsync(new { accountId, securityId = id, type = "Buy", tradeDate = "2025-01-03", quantity = 1, unitPrice, displayPriceUsd = 99, amountGbp = 80 });
        await RefreshAsync();

        var holding = (await GetCurrentAsync(accountId)).Groups.Items.Single().Holdings.Single();
        holding.Lines.Select(line => line.Estimate).ShouldBe(
        [
            new TradeEstimate { ForeignPrice = 100, ForeignCurrency = "USD", IsPriceEstimated = true },
            new TradeEstimate { ForeignPrice = 99, ForeignCurrency = "USD" },
        ]);
        holding.Lines.Select(line => line.ShareCost).ShouldBe([new ShareCost(100, true), new ShareCost(99, false)]);
        holding.ShareFigures.Cost.ShouldBe(new ShareCost(199, true));
    }

    [Fact]
    public async Task OldRates_AreAskedOnce_AndAWeekendGetsTheLastOneBeforeIt()
    {
        // The purchase is on a Saturday.
        await AddTradesAsync("T2", "E5", buyDate: "2024-06-01");
        await RefreshAsync();
        var asked = api.Prices.Asked.Count(text => text == "USD past");

        await RefreshAsync();

        api.Prices.Asked.Count(text => text == "USD past").ShouldBe(asked);
    }

    private async Task<(Guid AccountId, Guid SecurityId)> AddTradesAsync(string brokerCode, string accountCode, string buyDate = "2025-01-02")
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, brokerCode, accountCode);
        var securityId = await AddCompanyAsync($"Company {accountCode}");
        await AddUsdTradeAsync(accountId, securityId, "Buy", buyDate, 10, 100, 0.81m);
        await AddUsdTradeAsync(accountId, securityId, "Sell", "2025-01-03", 5, 120, 0.79m);
        (await api.Alex.PostAsJsonAsync("/api/trades/sales/approve-all", new { }, CancellationToken)).EnsureSuccessStatusCode();
        await RefreshAsync();
        return (accountId, securityId);
    }

    private async Task<Guid> AddCompanyAsync(string name)
    {
        var response = await api.Alex.PostAsJsonAsync("/api/trades/securities", new { name, quoteCurrency = "USD" }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }

    /// <summary>Only an import has an exchange rate, so it is added afterwards.</summary>
    private async Task AddUsdTradeAsync(Guid accountId, Guid securityId, string type, string tradeDate, int quantity, int price, decimal rate)
    {
        await AddAsync(new
        {
            accountId, securityId, type, tradeDate, quantity, unitPrice = new { amount = price, unit = "Dollars" }, amountGbp = quantity * price * rate,
        });
        await api.ExecuteSqlAsync($"UPDATE trades.AccountTransactions SET FxRateToGbp = {rate} WHERE AccountId = {accountId} AND FxRateToGbp IS NULL");
    }

    private async Task AddAsync(object transaction) =>
        (await api.Alex.PostAsJsonAsync("/api/trades/transactions", transaction, CancellationToken)).EnsureSuccessStatusCode();

    private async Task RefreshAsync()
    {
        api.Prices.RatesToGbp["USD"] = 0.8m;
        (await api.Alex.PostAsync(new Uri("/api/trades/prices/refresh", UriKind.Relative), null, CancellationToken)).EnsureSuccessStatusCode();
    }

    private async Task<CurrentResponse> GetCurrentAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<CurrentResponse>($"/api/trades/current?accountId={accountId}", CancellationToken))!;

    private async Task<HistoryResponse> GetHistoryAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<HistoryResponse>($"/api/trades/history?accountId={accountId}", CancellationToken))!;
}
