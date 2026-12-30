using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetCurrent;
using WealthAndWheels.Api.Features.Trades.GetReminders;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own accounts, because the data isn't reset between tests.</summary>
public sealed class CurrentEndpointTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Holding_ShowsItsValue_IncomeAndPlan()
    {
        var example = await AddExampleAsync("C1");

        var current = await GetAsync($"accountId={example.AccountId}");

        // Alder: 6 of 10 shares are left. They cost 600, earned 12 and are worth 6 x 150. The plan is 6 x 200.
        var alder = current.Groups.Items.Single(group => group.Name == "Alder C1").Holdings.ShouldHaveSingleItem();
        alder.Figures.ShouldBe(new CurrentFigures(1, 0, 600, 6, 12, 900, 300, 312, 52, 612, 102));
        alder.ShareFigures.ShouldBe(new ShareFigures("GBP", new ShareCost(600, false), 900, 300, 50));
        (alder.Quantity, alder.OpenedDate, alder.Plan).ShouldBe((6, new DateOnly(2025, 1, 2), new SellPlanResponse(200, "GBP")));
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
            .ShouldBe(new CurrentFigures(1, 1, 500, 0, 5, null, null, null, null, null, null));
        current.Total.ShouldBe(new CurrentFigures(2, 1, 1100, 6, 17, 900, 300, 312, 52, 612, 102));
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
        var withoutRate = await GetAsync($"accountId={accountId}");
        withoutRate.Total.ValueGbp.ShouldBeNull();
        withoutRate.Groups.Items.Single().ShareFigures.ShouldBe(new ShareFigures("NOK", null, 30, null, null));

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
    public async Task Plan_CanBeChangedAndRemoved()
    {
        var example = await AddExampleAsync("C7");

        await PlanAsync(api.Alex, example.AccountId, example.AlderId, 150);
        (await GetAlderAsync()).Plan.ShouldBe(new SellPlanResponse(150, "GBP"));

        await PlanAsync(api.Alex, example.AccountId, example.AlderId, null);
        (await GetAlderAsync()).Plan.ShouldBeNull();
        (await PlanAsync(api.Alex, example.AccountId, example.AlderId, 0)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        async Task<CurrentHoldingResponse> GetAlderAsync() =>
            (await GetAsync($"accountId={example.AccountId}")).Groups.Items.Single(group => group.Name == "Alder C7").Holdings.Single();
    }

    [Fact]
    public async Task Reminders_AreShown_UntilTheyAreDone()
    {
        var example = await AddExampleAsync("C11");
        await RemindAsync(new { text = "Without a date", securityId = example.AlderId });
        await RemindAsync(new { text = "With a date", securityId = example.AlderId, dueDate = "2031-02-03", plan = "Keep" });
        await RemindAsync(new { text = "Done", securityId = example.AlderId, isDone = true });

        var holdings = (await GetAsync($"accountId={example.AccountId}")).Groups.Items.SelectMany(group => group.Holdings).ToList();

        holdings.Single(holding => holding.SecurityId == example.AlderId).Reminders.ShouldBe(
            [new HoldingReminderResponse("With a date", new DateOnly(2031, 2, 3), ReminderPlan.Keep), new HoldingReminderResponse("Without a date", null, null)]);
        holdings.Single(holding => holding.SecurityId == example.BeechId).Reminders.ShouldBeEmpty();
    }

    [Fact]
    public async Task Reminders_HaveThePrice_AndTheAverageOfAllAccounts()
    {
        var example = await AddExampleAsync("C12");
        var otherId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "C13");
        await AddAsync(otherId, example.AlderId, "Buy", "2025-03-01", 2, 280);
        var foreignId = await AddCompanyAsync("Cedar C12");
        await SetPriceAsync(foreignId, 0.75m, "USD");
        (await api.Alex.PostAsJsonAsync("/api/trades/transactions", new
        {
            accountId = otherId, securityId = foreignId, type = "Buy", tradeDate = "2025-01-02", quantity = 3, amountGbp = 2, unitPrice = new { amount = 0.8765, unit = "Dollars" },
        }, CancellationToken)).EnsureSuccessStatusCode();
        var notHeldId = await AddCompanyAsync("Dogwood C12");
        foreach (var securityId in (Guid?[])[example.AlderId, example.BeechId, foreignId, notHeldId, null])
        {
            await RemindAsync(new { text = $"Prices {securityId}", securityId });
        }

        var prices = (await GetRemindersAsync("&includePrices=true")).Where(item => item.Text.StartsWith("Prices", StringComparison.Ordinal))
            .ToDictionary(item => item.SecurityId ?? Guid.Empty, item => item.Prices);

        // Alder: 6 shares for 600 and 2 for 280. Cedar: 3 shares cost 2.63 dollars in whole cents.
        prices[example.AlderId].ShouldBe(new SharePricesResponse("GBP", 150, false, 110, false, 36.36m));
        prices[example.BeechId].ShouldBe(new SharePricesResponse("GBP", null, false, 50, false, null));
        prices[foreignId].ShouldBe(new SharePricesResponse("USD", 0.75m, false, 0.8767m, false, -14.45m));
        (prices[notHeldId], prices[Guid.Empty]).ShouldBe((null, null));
        (await GetRemindersAsync("")).ShouldAllBe(item => item.Prices == null);

        async Task<IReadOnlyList<ReminderResponse>> GetRemindersAsync(string query) =>
            (await api.Alex.GetFromJsonAsync<RemindersResponse>($"/api/trades/reminders?pageSize=100{query}", CancellationToken))!.Reminders.Items;
    }

    [Fact]
    public async Task Join_KeepsOnePrice_AndOnePlanInEachAccount()
    {
        var example = await AddExampleAsync("C8");
        var otherId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "C9");
        var copyId = await AddCompanyAsync("Alder copy C8");
        await AddAsync(otherId, copyId, "Buy", "2025-03-01", 2, 280);
        await SetPriceAsync(copyId, 1);
        await PlanAsync(api.Alex, example.AccountId, copyId, 1);
        await PlanAsync(api.Alex, otherId, copyId, 300);

        (await api.Alex.PostAsJsonAsync($"/api/trades/securities/{copyId}/join", new { intoSecurityId = example.AlderId }, CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await GetAsync("pageSize=100")).Groups.Items.Single(group => group.Name == "Alder C8").Holdings
            .Select(holding => (holding.AccountCode, holding.Price!.Price, holding.Plan!.TargetPrice)).ShouldBe([("C8", 150, 200), ("C9", 150, 300)]);

        // Beech has no price, so it gets the one of its copy.
        var beechCopyId = await AddCompanyAsync("Beech copy C8");
        await SetPriceAsync(beechCopyId, 60);
        (await api.Alex.PostAsJsonAsync($"/api/trades/securities/{beechCopyId}/join", new { intoSecurityId = example.BeechId }, CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await GetAsync($"accountId={example.AccountId}")).Total.UnpricedCount.ShouldBe(0);
    }

    [Fact]
    public async Task AnotherUser_SeesNothing_AndCannotPlan()
    {
        var example = await AddExampleAsync("C10");

        var current = await GetAsync($"accountId={example.AccountId}", api.Robin);

        (current.Groups.TotalCount, current.Total.CostGbp).ShouldBe((0, 0));
        (await PlanAsync(api.Robin, example.AccountId, example.AlderId, 1)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    /// <summary>Alder has a price and a plan, and 4 of its 10 shares are sold. Beech has no price.</summary>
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
        (await PlanAsync(api.Alex, accountId, alderId, 200)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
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

    private async Task RemindAsync(object request) =>
        (await api.Alex.PutAsJsonAsync("/api/trades/reminders", request, CancellationToken)).EnsureSuccessStatusCode();

    private async Task SetPriceAsync(Guid securityId, decimal price, string currency = "GBP") =>
        (await api.Alex.PutAsJsonAsync("/api/trades/prices", new { prices = new[] { new { securityId, price, currency } } }, CancellationToken))
            .EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> PlanAsync(HttpClient client, Guid accountId, Guid securityId, int? targetPrice) =>
        client.PutAsJsonAsync("/api/trades/sell-plans", new { accountId, securityId, targetPrice, currency = "GBP" }, CancellationToken);

    private async Task<CurrentResponse> GetAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<CurrentResponse>($"/api/trades/current?{query}", CancellationToken))!;
}
