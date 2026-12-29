using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.GetHistory;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account, because the data isn't reset between tests.</summary>
public sealed class HistoryEndpointTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ByYear_AddsUpSalesAndTheirIncome_NewestFirst()
    {
        var account = await AddExampleAsync("H1");

        var history = await HistoryAsync($"accountId={account.Id}");

        history.Groups.Items.Select(group => (group.Name, group.Figures)).ShouldBe(
        [
            ("2025", new HistoryFigures(0, 0, 0, 0, 0, 2, 2, null)),
            ("2024", new HistoryFigures(2, 1000, 1040, 5, 40, 18, 58, 5.8m)),
            ("2023", new HistoryFigures(1, 500, 600, 7, 100, 10, 110, 22)),
        ]);
        history.Total.ShouldBe(new HistoryFigures(3, 1500, 1640, 12, 140, 30, 170, 11.33m));
        history.HeldIncomeGbp.ShouldBe(15);
        history.Groups.Items[0].OtherIncome.Select(income => (income.AccountCode, income.Line.SecurityName, income.Line.Date, income.Line.AmountGbp))
            .ShouldBe([("H1", "Beech H1", new DateOnly(2025, 2, 1), 2)]);
        history.Groups.Items[1].Sales.Select(sale => (sale.SaleDate, sale.SecurityName, sale.DaysHeld, sale.Figures)).ShouldBe(
        [
            (new DateOnly(2024, 6, 1), "Beech H1", 517, new HistoryFigures(1, 500, 400, 0, -100, 3, -97, -19.4m)),
            (new DateOnly(2024, 1, 2), "Alder H1", 366, new HistoryFigures(1, 500, 640, 5, 140, 15, 155, 31)),
        ]);
    }

    [Fact]
    public async Task Sale_ShowsWhatHappenedToItsShares_AndWhichPartOfItCounts()
    {
        var account = await AddExampleAsync("H6");

        var sale = (await HistoryAsync($"accountId={account.Id}&securityId={account.AlderId}&year=2024")).Groups.Items
            .ShouldHaveSingleItem().Sales.ShouldHaveSingleItem();

        sale.Lines.Select(line => (line.Type, line.Date, line.Quantity, line.FullQuantity, line.AmountGbp, line.FullAmountGbp, line.ChargesGbp)).ShouldBe(
        [
            (HoldingLineType.Buy, new DateOnly(2023, 1, 1), 5, 10, 500, 1000, 5),
            (HoldingLineType.Dividend, new DateOnly(2023, 3, 1), null, null, 10, 20, 0),
            (HoldingLineType.Dividend, new DateOnly(2024, 1, 1), null, null, 5, null, 0),
            (HoldingLineType.Sell, new DateOnly(2024, 1, 2), 5, null, 640, null, 0),
        ]);
    }

    [Fact]
    public async Task ByCompany_HasTheSameTotal_AndPages()
    {
        var account = await AddExampleAsync("H2");

        var history = await HistoryAsync($"groupBy=Company&accountId={account.Id}");

        history.Groups.Items.Select(group => (group.Name, group.Figures.SaleCount, group.Figures.IncomeGbp, group.Figures.TotalGbp))
            .ShouldBe([("Alder H2", 2, 25, 265), ("Beech H2", 1, 5, -95)]);
        history.Total.ShouldBe((await HistoryAsync($"accountId={account.Id}")).Total);

        var page = await HistoryAsync($"groupBy=Company&accountId={account.Id}&page=2&pageSize=1");
        page.Groups.Items.ShouldHaveSingleItem().Name.ShouldBe("Beech H2");
        (page.Groups.TotalCount, page.Total).ShouldBe((2, history.Total));
    }

    [Fact]
    public async Task Filters_ApplyToSalesAndIncome()
    {
        var account = await AddExampleAsync("H3");

        (await HistoryAsync($"accountId={account.Id}&year=2023")).Total.TotalGbp.ShouldBe(110);
        (await HistoryAsync($"accountId={account.Id}&year=2025")).Total.TotalGbp.ShouldBe(2);
        var alder = await HistoryAsync($"accountId={account.Id}&securityId={account.AlderId}");
        (alder.Total.TotalGbp, alder.HeldIncomeGbp).ShouldBe((265, 0));
    }

    [Fact]
    public async Task OnlyApprovedSalesCount_AndTheyKeepTheirApprovedCost()
    {
        var account = await AddExampleAsync("H4");

        // Changes the cost of both approved sales, and adds one that isn't approved.
        await AddAsync(account.Id, account.AlderId, "Buy", "2023-02-01", 10, 3000);
        await AddAsync(account.Id, account.AlderId, "Sell", "2024-08-01", 1, 900);

        var history = await HistoryAsync($"accountId={account.Id}&securityId={account.AlderId}");
        (history.WaitingCount, history.Total.SaleCount, history.Total.ProfitGbp).ShouldBe((1, 2, 240));
        history.Groups.Items.SelectMany(group => group.Sales).ShouldAllBe(sale => sale.Status == SaleStatus.NeedsReview);
    }

    [Fact]
    public async Task AnotherUser_SeesNothing()
    {
        var account = await AddExampleAsync("H5");

        var history = await HistoryAsync($"accountId={account.Id}", api.Robin);

        (history.Groups.TotalCount, history.WaitingCount, history.HeldIncomeGbp, history.Total.TotalGbp).ShouldBe((0, 0, 0, 0));
    }

    /// <summary>
    /// Alder is sold in two parts, Beech at a loss with two late dividends, and Cedar is still held. All sales are approved.
    /// </summary>
    private async Task<(Guid Id, Guid AlderId)> AddExampleAsync(string accountCode)
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
        var alderId = await AddCompanyAsync($"Alder {accountCode}");
        var beechId = await AddCompanyAsync($"Beech {accountCode}");
        var cedarId = await AddCompanyAsync($"Cedar {accountCode}");
        await AddAsync(accountId, alderId, "Buy", "2023-01-01", 10, 1000, feesGbp: 10);
        await AddAsync(accountId, alderId, "Dividend", "2023-03-01", null, 20);
        await AddAsync(accountId, alderId, "Sell", "2023-07-01", 5, 600, feesGbp: 2);
        await AddAsync(accountId, alderId, "Dividend", "2024-01-01", null, 5);
        await AddAsync(accountId, alderId, "Sell", "2024-01-02", 5, 640);
        await AddAsync(accountId, beechId, "Buy", "2023-01-01", 10, 500);
        await AddAsync(accountId, beechId, "Sell", "2024-06-01", 10, 400);
        await AddAsync(accountId, beechId, "Dividend", "2024-07-01", null, 3);
        await AddAsync(accountId, beechId, "Dividend", "2025-02-01", null, 2);
        await AddAsync(accountId, cedarId, "Buy", "2023-01-01", 10, 500);
        await AddAsync(accountId, cedarId, "Dividend", "2024-05-01", null, 15);
        (await api.Alex.PostAsJsonAsync("/api/trades/sales/approve-all", new { }, CancellationToken)).EnsureSuccessStatusCode();
        return (accountId, alderId);
    }

    private async Task<Guid> AddCompanyAsync(string name)
    {
        var response = await api.Alex.PostAsJsonAsync("/api/trades/securities", new { name, quoteCurrency = "GBP" }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }

    private async Task AddAsync(Guid accountId, Guid securityId, string type, string tradeDate, int? quantity, int amountGbp, int feesGbp = 0) =>
        (await api.Alex.PostAsJsonAsync(
            "/api/trades/transactions", new { accountId, securityId, type, tradeDate, quantity, amountGbp, feesGbp }, CancellationToken)).EnsureSuccessStatusCode();

    private async Task<HistoryResponse> HistoryAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<HistoryResponse>($"/api/trades/history?{query}", CancellationToken))!;
}
