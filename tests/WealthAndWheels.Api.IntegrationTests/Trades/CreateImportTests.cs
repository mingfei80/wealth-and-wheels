using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.CreateImport;
using WealthAndWheels.Api.Features.Trades.GetBrokers;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.GetTransactions;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.PreviewImport;
using static WealthAndWheels.Api.IntegrationTests.Trades.T1TestFile;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account, references and ISIN, because the data isn't reset between tests.</summary>
public sealed class CreateImportTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Import_SavesTransactionsAndCompanies()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S1");

        var saved = await ImportAsync(accountId, Create(
            "2025-01-01", "2025-01-31",
            Buy("2025-01-02", "S1-1", "US0000000011", "Saved Inc"), Dividend("2025-01-03", "US0000000011", "Saved Inc")));

        saved.ShouldBe(2);
        var rows = await ListAsync(accountId);
        rows.Select(row => (row.AmountGbp, row.FeesGbp, row.UnitPrice, row.PriceCurrency, row.SecurityName, row.IsManual)).ShouldBe(
        [
            (-100.15m, 0.15m, 12.5m, "USD", "Saved Inc", false),
            (4m, 0m, 0.5m, "USD", "Saved Inc", false),
        ]);
        (await CountSecuritiesAsync("US0000000011")).ShouldBe(1);
    }

    [Fact]
    public async Task Import_SavesOnlyWhatIsNew_WhenFilesOverlap()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S2");
        var dividend = Dividend("2025-01-31", "US0000000012", "Overlap Inc");
        var first = Create("2025-01-01", "2025-01-31", Deposit("2025-01-02", "S2-1", 50), dividend);
        var second = Create("2025-01-31", "2025-02-28", dividend, dividend, Deposit("2025-02-02", "S2-2", 60));

        (await ImportAsync(accountId, first)).ShouldBe(2);
        (await ImportAsync(accountId, first)).ShouldBe(0);
        (await ImportAsync(accountId, second)).ShouldBe(2);

        (await ListAsync(accountId)).Count.ShouldBe(4);
        (await CountSecuritiesAsync("US0000000012")).ShouldBe(1);
    }

    [Fact]
    public async Task Import_KeepsTheSavedRow_WhenTheReferenceHasOtherValues_OrIsInAnotherAccount()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S3");
        var otherAccountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S4");
        await ImportAsync(accountId, Create("2025-01-01", "2025-01-31", Deposit("2025-01-02", "S3-1", 50)));

        var changed = Create("2025-01-01", "2025-01-31", Deposit("2025-01-02", "S3-1", 99));
        (await PreviewMessageAsync(accountId, changed)).ShouldBe("Already saved with different values. The saved one is kept.");
        (await PreviewMessageAsync(otherAccountId, changed))
            .ShouldBe("Already saved in another account. Check that you picked the right one.");

        (await ImportAsync(accountId, changed)).ShouldBe(0);
        (await ListAsync(accountId)).ShouldHaveSingleItem().AmountGbp.ShouldBe(50m);
    }

    [Fact]
    public async Task Preview_WarnsAboutAGap_AfterTheLastImport()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S5");
        await ImportAsync(accountId, Create("2025-01-01", "2025-01-31", Deposit("2025-01-02", "S5-1", 50)));

        var preview = await PreviewAsync(accountId, Create("2025-03-01", "2025-03-31", Deposit("2025-03-02", "S5-2", 50)));

        preview.Gaps.ShouldBe([new ImportGap(new DateOnly(2025, 1, 31), new DateOnly(2025, 3, 1))]);

        var brokers = await api.Alex.GetFromJsonAsync<PagedList<BrokerResponse>>("/api/trades/brokers?pageSize=100", CancellationToken);
        brokers!.Items.SelectMany(broker => broker.Accounts).Single(account => account.Id == accountId)
            .ImportedToDate.ShouldBe(new DateOnly(2025, 1, 31));
    }

    [Fact]
    public async Task AnotherUser_CannotImportIntoTheAccount_AndHasTheirOwnReferences()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S6");
        var robinsAccountId = await TradesApiFixture.GetOrAddAccountAsync(api.Robin, "T1", "S6");
        var file = Create("2025-01-01", "2025-01-31", Buy("2025-01-02", "S6-1", "US0000000016", "Shared Inc"));
        await ImportAsync(accountId, file);

        (await SendAsync(api.Robin, "", accountId, file)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ImportAsync(robinsAccountId, file, api.Robin)).ShouldBe(1);
        (await ListAsync(accountId)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Import_AsksBeforeAddingAnIsin_ToACompanySavedByName()
    {
        const string isin = "US0000000017";
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "S7");
        var added = await api.Alex.PostAsJsonAsync(
            "/api/trades/securities", new { name = "Borealis plc", quoteCurrency = "USD" }, CancellationToken);
        var id = (await added.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
        var file = Create("2025-01-01", "2025-01-31", Buy("2025-01-05", "S7-1", isin, "Borealis"));

        (await PreviewAsync(accountId, file)).UnknownCompanies
            .ShouldBe([new UnknownCompany("Borealis", "Borealis", "USD", new CompanySuggestion(id, "Borealis plc"))]);
        (await SendAsync(api.Alex, "", accountId, file)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        object[] companies = [new { name = "Borealis", securityId = id }];
        (await SendAsync(api.Alex, "", accountId, file, companies)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ListAsync(accountId)).ShouldHaveSingleItem().SecurityId.ShouldBe(id);
        (await CountSecuritiesAsync(isin)).ShouldBe(1);
    }

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client, string path, Guid accountId, object file, object[]? companies = null) =>
        client.PostAsJsonAsync($"/api/trades/imports{path}", new { accountId, files = new[] { file }, companies }, CancellationToken);

    private async Task<int> ImportAsync(Guid accountId, object file, HttpClient? client = null)
    {
        var response = await SendAsync(client ?? api.Alex, "", accountId, file);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CreateImportResponse>(CancellationToken))!.SavedCount;
    }

    private async Task<ImportPreviewResponse> PreviewAsync(Guid accountId, object file) =>
        (await (await SendAsync(api.Alex, "/preview", accountId, file)).Content.ReadFromJsonAsync<ImportPreviewResponse>(CancellationToken))!;

    private async Task<string?> PreviewMessageAsync(Guid accountId, object file) =>
        (await PreviewAsync(accountId, file)).Rows.ShouldHaveSingleItem().Message;

    private async Task<IReadOnlyList<TransactionResponse>> ListAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<PagedList<TransactionResponse>>(
            $"/api/trades/transactions?accountId={accountId}&pageSize=100", CancellationToken))!.Items;

    private async Task<int> CountSecuritiesAsync(string isin) =>
        (await api.Alex.GetFromJsonAsync<PagedList<SecurityResponse>>($"/api/trades/securities?search={isin}", CancellationToken))!.TotalCount;
}
