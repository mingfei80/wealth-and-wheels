using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.GetCurrent;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own accounts, because the data isn't reset between tests.</summary>
public sealed class CurrentEndpointTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Holding_ShowsItsValue_AndIncome()
    {
        var example = await AddExampleAsync("C1");

        var current = await GetAsync($"accountId={example.AccountId}");

        // Alder: 6 of 10 shares are left. They cost 600, earned 12 and are worth 6 x 150.
        var alder = current.Groups.Items.Single(group => group.Name == "Alder C1").Holdings.ShouldHaveSingleItem();
        alder.Figures.ShouldBe(new CurrentFigures(1, 0, 600, 6, 12, 900, 300, 312, 52));
        (alder.Quantity, alder.OpenedDate).ShouldBe((6, new DateOnly(2025, 1, 2)));
        alder.DaysHeld.ShouldBe(DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - new DateOnly(2025, 1, 2).DayNumber);
        alder.Lines.Select(line => (line.Type, line.Quantity, line.AmountGbp, line.FullAmountGbp)).ShouldBe(
            [(HoldingLineType.Buy, 6, 600, 1000), (HoldingLineType.Dividend, null, 12, 20)]);
    }

    [Fact]
    public async Task HoldingWithoutAPrice_IsOnlyInTheCostAndTheIncome()
    {
        var example = await AddExampleAsync("C2");

        var current = await GetAsync($"accountId={example.AccountId}");

        // Beech has no price: it cost 500 and earned 5.
        current.Groups.Items.Single(group => group.Name == "Beech C2").Figures
            .ShouldBe(new CurrentFigures(1, 1, 500, 0, 5, null, null, null, null));
        current.Total.ShouldBe(new CurrentFigures(2, 1, 1100, 6, 17, 900, 300, 312, 52));
    }

    [Fact]
    public async Task ByAccount_HasTheSameTotal_AndACompanyInTwoAccountsIsOneGroup()
    {
        var example = await AddExampleAsync("C3");
        var otherId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "C4");
        await AddAsync(otherId, example.AlderId, "Buy", "2025-03-01", 2, 280);

        var byCompany = await GetAsync("pageSize=100");
        var byAccount = await GetAsync("pageSize=100&groupBy=Account");

        byAccount.Total.ShouldBe(byCompany.Total);
        var alder = byCompany.Groups.Items.Single(group => group.Name == "Alder C3");
        (alder.Holdings.Select(holding => holding.AccountCode), alder.Figures.ValueGbp).ShouldSatisfyAllConditions(
            item => item.Item1.ShouldBe(["C3", "C4"]), item => item.ValueGbp.ShouldBe(1200));
        byAccount.Groups.Items.Single(group => group.Name == "C4 · Made-up account").Figures.ProfitGbp.ShouldBe(20);
        (await GetAsync("pageSize=1&page=2")).Groups.Items.ShouldHaveSingleItem().Name.ShouldBe(byCompany.Groups.Items[1].Name);
    }

    [Fact]
    public async Task ForeignPrice_UsesTheLatestRate_AndIsLeftOutWithoutOne()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "C5");
        var id = await AddCompanyAsync("Cedar C5");
        await AddAsync(accountId, id, "Buy", "2025-01-02", 3, 20);
        await SetPriceAsync(id, 10, "NOK");
        (await GetAsync($"accountId={accountId}")).Total.ValueGbp.ShouldBeNull();

        await api.ExecuteSqlAsync($"INSERT trades.FxRates (Id, Currency, RateDate, RateToGbp) VALUES (NEWID(), 'NOK', '2025-01-02', 0.5), (NEWID(), 'NOK', '2025-01-03', 0.7777)");

        (await GetAsync($"accountId={accountId}")).Total.ValueGbp.ShouldBe(23.33m);
    }

    [Fact]
    public async Task SoldShares_AreNotShown_ButAWarningIsCounted()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "C6");
        var id = await AddCompanyAsync("Dogwood C6");
        await AddAsync(accountId, id, "Buy", "2025-01-02", 3, 20);
        await AddAsync(accountId, id, "Sell", "2025-01-03", 4, 20);

        var current = await GetAsync($"accountId={accountId}");

        (current.Groups.TotalCount, current.WarningCount, current.Total.CostGbp).ShouldBe((0, 1, 0));
    }

    [Fact]
    public async Task AnotherUser_SeesNothing()
    {
        var example = await AddExampleAsync("C10");

        var current = await GetAsync($"accountId={example.AccountId}", api.Robin);

        (current.Groups.TotalCount, current.Total.CostGbp).ShouldBe((0, 0));
    }

    /// <summary>Alder has a price, and 4 of its 10 shares are sold. Beech has no price.</summary>
    private async Task<(Guid AccountId, Guid AlderId, Guid BeechId)> AddExampleAsync(string accountCode)
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
        var alderId = await AddCompanyAsync($"Alder {accountCode}");
        var beechId = await AddCompanyAsync($"Beech {accountCode}");
        await AddAsync(accountId, alderId, "Buy", "2025-01-02", 10, 1000, feesGbp: 10);
        await AddAsync(accountId, alderId, "Dividend", "2025-02-01", null, 20);
        await AddAsync(accountId, alderId, "Sell", "2025-02-02", 4, 500);
        await AddAsync(accountId, beechId, "Buy", "2025-01-02", 10, 500);
        await AddAsync(accountId, beechId, "Dividend", "2025-02-01", null, 5);
        await SetPriceAsync(alderId, 150);
        return (accountId, alderId, beechId);
    }

    private async Task<Guid> AddCompanyAsync(string name)
    {
        var response = await api.Alex.PostAsJsonAsync("/api/trades/securities", new { name, quoteCurrency = "GBP" }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }

    private async Task AddAsync(Guid accountId, Guid securityId, string type, string tradeDate, int? quantity, int amountGbp, int feesGbp = 0) =>
        (await api.Alex.PostAsJsonAsync(
            "/api/trades/transactions", new { accountId, securityId, type, tradeDate, quantity, amountGbp, feesGbp }, CancellationToken)).EnsureSuccessStatusCode();

    private Task SetPriceAsync(Guid securityId, decimal price, string currency = "GBP") =>
        api.ExecuteSqlAsync($"""
            INSERT trades.SecurityPrices (Id, UserId, SecurityId, Price, Currency, QuotedAt, CheckedAt, Source)
            SELECT NEWID(), UserId, Id, {price}, {currency}, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'TypedIn' FROM trades.Securities WHERE Id = {securityId}
            """);

    private async Task<CurrentResponse> GetAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<CurrentResponse>($"/api/trades/current?{query}", CancellationToken))!;
}
