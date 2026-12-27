using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.GetHoldings;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.PreviewCompanyEvent;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account and companies, because the data isn't reset between tests.</summary>
public sealed class CompanyEventEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private const string Events = "/api/trades/company-events";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_ShowsTheEffect_AndOnlyCreateSavesIt()
    {
        var (accountId, securityId) = await BuyAsync("E1", "Aspen plc");
        var split = new { type = "Split", securityId, effectiveDate = "2025-02-01", sharesBefore = 1, sharesAfter = 20 };

        var response = await PostAsync(Events + "/preview", split);

        (await response.Content.ReadFromJsonAsync<List<HoldingChangeResponse>>(CancellationToken))
            .ShouldBe([new HoldingChangeResponse("E1", "Aspen plc", 100, 2000)]);
        (await HoldingAsync(accountId)).Quantity.ShouldBe(100);

        (await PostAsync(Events, split)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await HoldingAsync(accountId)).Quantity.ShouldBe(2000);
        (await PostAsync(Events, split)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Buyout_UsesThePayment()
    {
        var (accountId, securityId) = await BuyAsync("E2", "Birch plc");
        await AddTransactionAsync(new { accountId, securityId, type = "CompanyPayment", tradeDate = "2025-03-05", amountGbp = 60 });
        var payment = (await HoldingAsync(accountId)).OpenPayment!;
        payment.AmountGbp.ShouldBe(60);

        (await PostAsync(Events, new
        {
            type = "Buyout", securityId, effectiveDate = "2025-03-01", cashAccountTransactionId = payment.TransactionId, quantity = 40,
        })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var holding = await HoldingAsync(accountId);
        (holding.Quantity, holding.OpenPayment).ShouldBe((60, null));
    }

    [Fact]
    public async Task Create_Returns400_WhenAFieldIsMissing()
    {
        var securityId = await AddCompanyAsync("Cherry plc");
        object[] requests =
        [
            new { type = "Split", securityId, effectiveDate = "2025-02-01", sharesAfter = 2 },
            new { type = "Split", securityId, effectiveDate = "2025-02-01", sharesBefore = 0, sharesAfter = 2 },
            new { type = "Merger", securityId, effectiveDate = "2025-02-01", sharesBefore = 1, sharesAfter = 2 },
            new { type = "Merger", securityId, effectiveDate = "2025-02-01", sharesBefore = 1, sharesAfter = 2, newSecurityId = securityId },
            new { type = "Buyout", securityId, effectiveDate = "2025-02-01" },
            new { type = "WriteOff", securityId, effectiveDate = "2999-02-01" },
        ];

        foreach (var request in requests)
        {
            (await PostAsync(Events, request)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, request.ToString());
        }
    }

    [Fact]
    public async Task AnotherUser_CannotUseCompaniesOrPayments()
    {
        var (accountId, securityId) = await BuyAsync("E4", "Elder plc");
        await AddTransactionAsync(new { accountId, securityId, type = "CompanyPayment", tradeDate = "2025-03-05", amountGbp = 60 });
        var paymentId = (await HoldingAsync(accountId)).OpenPayment!.TransactionId;
        var writeOff = new { type = "WriteOff", securityId, effectiveDate = "2025-02-01" };
        var robinsId = await AddCompanyAsync("Robin's company", api.Robin);

        HttpResponseMessage[] responses =
        [
            await PostAsync(Events, writeOff, api.Robin),
            await PostAsync(Events + "/preview", writeOff, api.Robin),
            await PostAsync(Events, new { type = "Merger", securityId = robinsId, effectiveDate = "2025-02-01", sharesBefore = 1, sharesAfter = 1, newSecurityId = securityId }, api.Robin),
            await PostAsync(Events, new { type = "Buyout", securityId = robinsId, effectiveDate = "2025-02-01", cashAccountTransactionId = paymentId }, api.Robin),
        ];

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.NotFound);
        (await api.Robin.GetFromJsonAsync<PagedList<HoldingResponse>>("/api/trades/holdings", CancellationToken))!.TotalCount.ShouldBe(0);
    }

    /// <summary>A new account that bought 100 shares of a new company.</summary>
    private async Task<(Guid AccountId, Guid SecurityId)> BuyAsync(string accountCode, string company)
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
        var securityId = await AddCompanyAsync(company);
        await AddTransactionAsync(new { accountId, securityId, type = "Buy", tradeDate = "2025-01-02", quantity = 100, amountGbp = 150 });
        return (accountId, securityId);
    }

    private async Task AddTransactionAsync(object transaction) =>
        (await PostAsync("/api/trades/transactions", transaction)).EnsureSuccessStatusCode();

    private async Task<Guid> AddCompanyAsync(string name, HttpClient? client = null)
    {
        var response = await PostAsync("/api/trades/securities", new { name, quoteCurrency = "GBP" }, client);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }

    private Task<HttpResponseMessage> PostAsync(string uri, object body, HttpClient? client = null) =>
        (client ?? api.Alex).PostAsJsonAsync(uri, body, CancellationToken);

    private async Task<HoldingResponse> HoldingAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<PagedList<HoldingResponse>>("/api/trades/holdings?pageSize=100", CancellationToken))!
            .Items.Single(holding => holding.AccountId == accountId);
}
