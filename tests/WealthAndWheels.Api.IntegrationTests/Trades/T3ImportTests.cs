using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetTransactions;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.PreviewImport;
using static WealthAndWheels.Api.IntegrationTests.Trades.T3TestFile;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account, references and companies, because the data isn't reset between tests.</summary>
public sealed class T3ImportTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Import_AsksForACompanyOnce_AndRemembersItsNames()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "C1");
        var capital = Create(Buy("B101", "Acme plc Ordinary 25p"), TransferIn);
        var income = Create(Dividend("Acme plc Ordinary Shares 30p"), TransferOut);

        var preview = await PreviewAsync(accountId, capital, income);
        preview.UnknownCompanies.ShouldBe(
        [
            new UnknownCompany("Acme plc Ordinary 25p", "Acme plc", "GBP", null),
            new UnknownCompany("Acme plc Ordinary Shares 30p", "Acme plc", "GBP", null),
        ]);
        preview.MissingFiles.ShouldBeEmpty();

        var refused = await SendAsync("", accountId, null, capital, income);
        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await refused.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("Confirm which company");

        object[] choices = [.. preview.UnknownCompanies.Select(item => new { item.Name, NewName = item.SuggestedNewName, QuoteCurrency = "GBP" })];
        (await SendAsync("", accountId, choices, capital, income)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var rows = await ListAsync(accountId);
        rows.Select(row => (row.SecurityName, row.AmountGbp)).ShouldBe([("Acme plc", -1511.95m), ("Acme plc", 5m)], ignoreOrder: true);
        rows.Select(row => row.SecurityId).Distinct().ShouldHaveSingleItem();
        var again = await PreviewAsync(accountId, capital, income);
        again.UnknownCompanies.ShouldBeEmpty();
        again.Rows.ShouldAllBe(row => row.Status == ImportRowStatus.AlreadySaved);
    }

    [Fact]
    public async Task Import_LinksANewNameToASavedCompany_ButNotToAnotherUsers()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "C2");
        var id = await AddCompanyAsync(api.Alex);
        var robinsId = await AddCompanyAsync(api.Robin);
        var file = Create(Buy("B201", "Borealis Group plc Ordinary 5p"));

        (await PreviewAsync(accountId, file)).UnknownCompanies.ShouldHaveSingleItem()
            .Suggestion.ShouldBe(new CompanySuggestion(id, "Borealis"));

        (await SendAsync("", accountId, [Choice(robinsId)], file)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SendAsync("", accountId, [Choice(id)], file)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ListAsync(accountId)).ShouldHaveSingleItem().SecurityId.ShouldBe(id);

        static object Choice(Guid securityId) => new { name = "Borealis Group plc Ordinary 5p", securityId };
    }

    [Fact]
    public async Task Preview_WarnsWhenTheOtherKindOfFileIsMissing()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "C3");

        (await PreviewAsync(accountId, Create(TransferIn))).MissingFiles
            .ShouldBe([new MissingFile(FileKind.Income, new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 10))]);
    }

    [Fact]
    public async Task Preview_Returns400_WhenTheFileIsFromAnotherTypeOfAccount()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "C4");

        var response = await SendAsync("/preview", accountId, null, Create(TransferIn, LifetimeIsaFee));

        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("from another type of account");
    }

    [Fact]
    public async Task Import_SavesAReinvestedDividendAndItsBuy_WithoutTheMoveBetweenThem()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "C5");
        object[] files = [Create(ReinvestmentIn, Buy("B301", "Cygnus plc")), Create(Dividend("Cygnus plc"), ReinvestmentOut)];
        object[] choices = [new { name = "Cygnus plc", newName = "Cygnus", quoteCurrency = "GBP" }];

        (await SendAsync("", accountId, choices, files)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await ListAsync(accountId)).Select(row => row.AmountGbp).ShouldBe([-1511.95m, 5m], ignoreOrder: true);
    }

    private static async Task<Guid> AddCompanyAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/trades/securities", new { name = "Borealis", quoteCurrency = "GBP" }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<CompanySuggestion>(CancellationToken))!.Id;
    }

    private Task<HttpResponseMessage> SendAsync(string path, Guid accountId, object[]? companies, params object[] files) =>
        api.Alex.PostAsJsonAsync($"/api/trades/imports{path}", new { accountId, files, companies }, CancellationToken);

    private async Task<ImportPreviewResponse> PreviewAsync(Guid accountId, params object[] files)
    {
        var response = await SendAsync("/preview", accountId, null, files);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ImportPreviewResponse>(CancellationToken))!;
    }

    private async Task<IReadOnlyList<TransactionResponse>> ListAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<PagedList<TransactionResponse>>(
            $"/api/trades/transactions?accountId={accountId}&pageSize=100", CancellationToken))!.Items;
}
