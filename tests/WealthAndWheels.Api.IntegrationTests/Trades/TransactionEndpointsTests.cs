using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetBrokers;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.GetTransactions;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class TransactionEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private readonly HttpClient _alex = api.Alex;
    private readonly HttpClient _robin = api.Robin;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_StoresPoundsAndASignedAmount()
    {
        var (accountId, securityId) = await SetUpAsync("A");

        var response = await CreateAsync(_alex, new
        {
            accountId, securityId, type = "Buy", tradeDate = "2025-01-02",
            quantity = 10.0123456789m, unitPrice = new { amount = 150m, unit = "Pence" }, feesGbp = 1m, amountGbp = 16.02m,
        });
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var saved = (await ListAsync(_alex, $"accountId={accountId}")).Items.ShouldHaveSingleItem();
        saved.ShouldBe(new TransactionResponse(
            saved.Id, accountId, "A1", "Made-up account", securityId, "Company A", TransactionType.Buy, new DateOnly(2025, 1, 2),
            10.0123456789m, 1.5m, "GBP", null, 1m, -16.02m, null, true));
    }

    [Theory]
    [InlineData("Buy", "2025-01-02", 10, "Choose a company.")]
    [InlineData("Dividend", "2025-01-02", 10, "Choose a company.")]
    [InlineData("Deposit", "2999-01-01", 10, "The date must be between 1990 and today.")]
    [InlineData("Deposit", "2025-01-02", -10, "AmountGbp")]
    [InlineData("Deposit", "2025-01-02", 0.0000001, "AmountGbp")]
    public async Task Create_Returns400_WhenTheInputIsInvalid(string type, string tradeDate, double amountGbp, string message)
    {
        var response = await CreateAsync(_alex, new { accountId = Guid.NewGuid(), type, tradeDate, amountGbp = (decimal)amountGbp, quantity = 1 });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain(message);
    }

    [Fact]
    public async Task List_FiltersSortsAndPages()
    {
        var (accountId, securityId) = await SetUpAsync("B");
        await CreateAsync(_alex, new { accountId, type = "Deposit", tradeDate = "2025-01-01", amountGbp = 500 });
        await CreateAsync(_alex, new { accountId, securityId, type = "Dividend", tradeDate = "2025-02-01", amountGbp = 5 });
        await CreateAsync(_alex, new { accountId, type = "Fee", tradeDate = "2025-03-01", amountGbp = 2 });

        (await AmountsAsync("")).ShouldBe([500m, 5m, -2m]);
        (await AmountsAsync("&sortDirection=Desc")).ShouldBe([-2m, 5m, 500m]);
        (await AmountsAsync("&sortBy=amountGbp")).ShouldBe([-2m, 5m, 500m]);
        (await AmountsAsync("&type=Fee")).ShouldBe([-2m]);
        (await AmountsAsync($"&securityId={securityId}")).ShouldBe([5m]);
        (await AmountsAsync("&fromDate=2025-01-01&toDate=2025-02-01")).ShouldBe([500m, 5m]);

        foreach (var column in new[] { "accountCode", "securityName", "type" })
        {
            (await AmountsAsync($"&sortBy={column}")).Count.ShouldBe(3);
        }

        var page = await ListAsync(_alex, $"accountId={accountId}&page=2&pageSize=2");
        page.TotalCount.ShouldBe(3);
        page.Items.ShouldHaveSingleItem().AmountGbp.ShouldBe(-2m);

        async Task<List<decimal>> AmountsAsync(string query) =>
            [.. (await ListAsync(_alex, $"accountId={accountId}{query}")).Items.Select(item => item.AmountGbp)];
    }

    [Fact]
    public async Task Update_ReplacesTheValues()
    {
        var (accountId, securityId) = await SetUpAsync("E");
        await CreateAsync(_alex, new { accountId, type = "Deposit", tradeDate = "2025-01-01", amountGbp = 500, note = "Wrong" });
        var id = (await ListAsync(_alex, $"accountId={accountId}")).Items.Single().Id;

        var request = new { accountId, securityId, type = "Sell", tradeDate = "2025-01-03", quantity = 2, amountGbp = 50 };
        (await UpdateAsync(_alex, id, request)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var saved = (await ListAsync(_alex, $"accountId={accountId}")).Items.ShouldHaveSingleItem();
        saved.ShouldBe(new TransactionResponse(
            id, accountId, "E1", "Made-up account", securityId, "Company E", TransactionType.Sell, new DateOnly(2025, 1, 3),
            2m, null, null, null, 0m, 50m, null, true));
    }

    [Fact]
    public async Task Delete_RemovesTheTransaction()
    {
        var (accountId, _) = await SetUpAsync("F");
        await CreateAsync(_alex, new { accountId, type = "Deposit", tradeDate = "2025-01-01", amountGbp = 500 });
        var id = (await ListAsync(_alex, $"accountId={accountId}")).Items.Single().Id;

        (await DeleteAsync(_alex, id)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await ListAsync(_alex, $"accountId={accountId}")).TotalCount.ShouldBe(0);
        (await DeleteAsync(_alex, id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ImportedTransaction_CannotBeChangedOrDeleted()
    {
        var (accountId, _) = await SetUpAsync("G");
        var deposit = new { accountId, type = "Deposit", tradeDate = "2025-01-01", amountGbp = 500 };
        await CreateAsync(_alex, deposit);
        await api.ExecuteSqlAsync($"UPDATE trades.AccountTransactions SET RowHash = 'made-up' WHERE AccountId = {accountId}");
        var saved = (await ListAsync(_alex, $"accountId={accountId}")).Items.Single();

        saved.IsManual.ShouldBeFalse();
        (await UpdateAsync(_alex, saved.Id, deposit)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await DeleteAsync(_alex, saved.Id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeTransactions_OrUseTheAccountOrSecurity()
    {
        var (accountId, securityId) = await SetUpAsync("C");
        var (robinsAccountId, _) = await SetUpAsync("D", _robin);
        var deposit = new { accountId, type = "Deposit", tradeDate = "2025-01-01", amountGbp = 500 };
        await CreateAsync(_alex, deposit);

        (await ListAsync(_robin, $"accountId={accountId}")).TotalCount.ShouldBe(0);
        (await CreateAsync(_robin, deposit)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var dividend = new { accountId = robinsAccountId, securityId, type = "Dividend", tradeDate = "2025-01-01", amountGbp = 5 };
        (await CreateAsync(_robin, dividend)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var id = (await ListAsync(_alex, $"accountId={accountId}")).Items.Single().Id;
        var robinsDeposit = new { accountId = robinsAccountId, type = "Deposit", tradeDate = "2025-01-01", amountGbp = 1 };
        (await UpdateAsync(_robin, id, robinsDeposit)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await DeleteAsync(_robin, id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ListAsync(_alex, $"accountId={accountId}")).Items.ShouldHaveSingleItem().AmountGbp.ShouldBe(500m);
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, object request) =>
        client.PostAsJsonAsync("/api/trades/transactions", request, CancellationToken);

    private static Task<HttpResponseMessage> UpdateAsync(HttpClient client, Guid id, object request) =>
        client.PutAsJsonAsync($"/api/trades/transactions/{id}", request, CancellationToken);

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid id) =>
        client.DeleteAsync(new Uri($"/api/trades/transactions/{id}", UriKind.Relative), CancellationToken);

    private static async Task<PagedList<TransactionResponse>> ListAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<PagedList<TransactionResponse>>($"/api/trades/transactions?{query}", CancellationToken))!;

    /// <summary>Adds a made-up broker, account and company whose codes start with the prefix.</summary>
    private async Task<(Guid AccountId, Guid SecurityId)> SetUpAsync(string prefix, HttpClient? client = null)
    {
        client ??= _alex;
        await client.PostAsJsonAsync("/api/trades/brokers", new { code = $"{prefix}T", name = "Made-up broker" }, CancellationToken);
        var broker = await GetBrokerAsync();
        await client.PostAsJsonAsync(
            "/api/trades/accounts",
            new { brokerId = broker.Id, code = $"{prefix}1", name = "Made-up account", accountType = "Isa" },
            CancellationToken);

        var security = await client.PostAsJsonAsync(
            "/api/trades/securities", new { name = $"Company {prefix}", quoteCurrency = "GBP" }, CancellationToken);
        return (
            (await GetBrokerAsync()).Accounts.Single().Id,
            (await security.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id);

        async Task<BrokerResponse> GetBrokerAsync() =>
            (await client.GetFromJsonAsync<PagedList<BrokerResponse>>("/api/trades/brokers?pageSize=100", CancellationToken))!
                .Items.Single(broker => broker.Code == $"{prefix}T");
    }
}
