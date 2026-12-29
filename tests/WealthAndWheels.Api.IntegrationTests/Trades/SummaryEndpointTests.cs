using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.GetSummary;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account, because the data isn't reset between tests. No sale is approved.</summary>
public sealed class SummaryEndpointTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Years_CountEveryAmountWhenItWasPaid_NewestFirst()
    {
        var accountId = await AddExampleAsync("M1");

        var summary = await GetAsync($"accountId={accountId}");

        // Paid in, taken out, sale profit, dividends, bonuses, interest, fees and tax, total, charges.
        summary.Years.Select(year => (year.Year, year.Figures)).ShouldBe(
        [
            (2025, new YearFigures(0, 0, 0, 0, 0, 0, -1, -1, 0)),
            (2024, new YearFigures(0, -300, 140, 5, 0, 4, 0, 149, 5)),
            (2023, new YearFigures(2000, 0, 0, 20, 500, 0, -3, 517, 10)),
        ]);
        summary.YearsTotal.ShouldBe(new YearFigures(2000, -300, 140, 25, 500, 4, -4, 665, 15));
    }

    [Fact]
    public async Task Worth_IsWhatWasPaidIn_MinusWhatWasTakenOut_PlusTheReturn()
    {
        var accountId = await AddExampleAsync("M2");

        var summary = await GetAsync($"accountId={accountId}");

        // 5 Alder shares cost 500 and are worth 750. Beech has no price, so its shares count at the 200 they cost.
        summary.UnrealisedGbp.ShouldBe(250);
        summary.UnpricedCount.ShouldBe(1);
        summary.Total.ShouldBe(new AccountFigures(950, 1665, 2615, 2000, -300, 915, 45.75m));
        summary.Total.WorthGbp.ShouldBe(2000 - 300 + 915);
        summary.Accounts.ShouldBe([new AccountSummaryResponse("M2", "Made-up account", summary.Total)]);
    }

    [Fact]
    public async Task AllAccounts_AddUpToTheTotal()
    {
        await AddExampleAsync("M3");
        await AddExampleAsync("M4");

        var summary = await GetAsync("");

        summary.Accounts.Select(account => account.Code).ShouldBeInOrder();
        summary.Accounts.Count.ShouldBeGreaterThan(1);
        summary.Total.WorthGbp.ShouldBe(summary.Accounts.Sum(account => account.Figures.WorthGbp));
        summary.Total.ReturnGbp.ShouldBe(summary.Accounts.Sum(account => account.Figures.ReturnGbp));
        summary.Total.ReturnGbp.ShouldBe(summary.YearsTotal.TotalGbp + summary.UnrealisedGbp);
        summary.YearsTotal.TotalGbp.ShouldBe(summary.Years.Sum(year => year.Figures.TotalGbp));
    }

    [Fact]
    public async Task CompanyPayment_CountsWhenItsEventIsAdded_InTheYearOfTheEvent()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "M5");
        var securityId = await AddCompanyAsync("Cedar M5");
        await AddAsync(accountId, "Buy", "2022-01-02", 300, securityId, quantity: 10);
        await AddAsync(accountId, "CompanyPayment", "2024-01-05", 360, securityId);
        var before = await GetAsync($"accountId={accountId}");
        (before.WarningCount, before.Total.CashGbp, before.Total.ReturnGbp).ShouldBe((1, 60, 0));

        await api.ExecuteSqlAsync($"""
            INSERT trades.CompanyEvents (Id, UserId, SecurityId, Type, EffectiveDate, CashAccountTransactionId)
            SELECT NEWID(), UserId, SecurityId, 'Buyout', '2023-12-30', Id FROM trades.AccountTransactions
            WHERE AccountId = {accountId} AND Type = 'CompanyPayment'
            """);

        var after = await GetAsync($"accountId={accountId}");
        (after.WarningCount, after.Total.ReturnGbp, after.Total.ReturnPercent).ShouldBe((0, 60, null));
        after.Years.Select(year => (year.Year, year.Figures.SaleProfitGbp)).ShouldBe([(2024, 0), (2023, 60), (2022, 0)]);
    }

    [Fact]
    public async Task CompanyWithoutPrice_CountsOnce_WhenTwoAccountsHoldIt()
    {
        var before = await GetAsync("");
        var securityId = await AddCompanyAsync("Dogwood M7");
        foreach (var accountCode in new[] { "M7", "M8" })
        {
            var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
            await AddAsync(accountId, "Buy", "2024-01-02", 10, securityId, quantity: 1);
        }

        (await GetAsync("")).UnpricedCount.ShouldBe(before.UnpricedCount + 1);
    }

    [Fact]
    public async Task AnotherUser_SeesNothing()
    {
        var accountId = await AddExampleAsync("M6");

        foreach (var query in new[] { "", $"accountId={accountId}" })
        {
            var summary = await GetAsync(query, api.Robin);
            (summary.Accounts.Count, summary.Years.Count).ShouldBe((0, 0));
            summary.Total.ShouldBe(new AccountFigures(0, 0, 0, 0, 0, 0, null));
        }
    }

    /// <summary>Half of the Alder shares are sold a year later. Beech has no price. The bonus isn't from a company.</summary>
    private async Task<Guid> AddExampleAsync(string accountCode)
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
        var alderId = await AddCompanyAsync($"Alder {accountCode}");
        var beechId = await AddCompanyAsync($"Beech {accountCode}");
        await AddAsync(accountId, "Deposit", "2023-01-02", 2000);
        await AddAsync(accountId, "Buy", "2023-01-03", 1000, alderId, quantity: 10, feesGbp: 10);
        await AddAsync(accountId, "Dividend", "2023-06-01", 20, alderId);
        await AddAsync(accountId, "Fee", "2023-07-01", 3);
        await AddAsync(accountId, "Bonus", "2023-12-31", 500);
        await AddAsync(accountId, "Dividend", "2024-01-01", 5, alderId);
        await AddAsync(accountId, "Interest", "2024-02-01", 4);
        await AddAsync(accountId, "Sell", "2024-03-01", 640, alderId, quantity: 5, feesGbp: 5);
        await AddAsync(accountId, "Withdrawal", "2024-04-01", 300);
        await AddAsync(accountId, "Buy", "2024-06-01", 200, beechId, quantity: 4);
        await AddAsync(accountId, "Tax", "2025-01-05", 1);
        (await api.Alex.PutAsJsonAsync(
            "/api/trades/prices", new { prices = new[] { new { securityId = alderId, price = 150, currency = "GBP" } } }, CancellationToken))
            .EnsureSuccessStatusCode();
        return accountId;
    }

    private async Task<Guid> AddCompanyAsync(string name)
    {
        var response = await api.Alex.PostAsJsonAsync("/api/trades/securities", new { name, quoteCurrency = "GBP" }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }

    private async Task AddAsync(
        Guid accountId, string type, string tradeDate, int amountGbp, Guid? securityId = null, int? quantity = null, int feesGbp = 0) =>
        (await api.Alex.PostAsJsonAsync(
            "/api/trades/transactions", new { accountId, securityId, type, tradeDate, quantity, amountGbp, feesGbp }, CancellationToken)).EnsureSuccessStatusCode();

    private async Task<SummaryResponse> GetAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<SummaryResponse>($"/api/trades/summary?{query}", CancellationToken))!;
}
