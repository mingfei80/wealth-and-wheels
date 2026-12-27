using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetTransactions;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.PreviewImport;
using static WealthAndWheels.Api.IntegrationTests.Trades.T2TestFile;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account, references and companies, because the data isn't reset between tests.</summary>
public sealed class T2ImportTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Import_SavesBothKinds_ButNotCompanyEvents()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T2", "D1");
        object[] files = [TradesFile(Buy("V1", "Acme Inc (24 Hours)"), FreeShares("Acme Inc")), CashFile(Deposit, Interest, TradePayment)];

        var preview = await PreviewAsync(accountId, files);
        preview.UnknownCompanies.ShouldBe([new UnknownCompany("Acme Inc", "Acme Inc", "USD", null)]);
        preview.MissingFiles.ShouldBeEmpty();
        preview.Rows.Count(row => row.Status == ImportRowStatus.New).ShouldBe(3);
        preview.Rows.Count(row => row.Status == ImportRowStatus.CompanyEvent).ShouldBe(1);

        object[] choices = [new { name = "Acme Inc", newName = "Acme Inc", quoteCurrency = "USD" }];
        (await SendAsync("", accountId, choices, files)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var rows = await ListAsync(accountId);
        rows.Select(row => row.AmountGbp).ShouldBe([-100m, 500m, 1.25m], ignoreOrder: true);
        (await PreviewAsync(accountId, files)).Rows
            .ShouldAllBe(row => row.Status == ImportRowStatus.AlreadySaved || row.Status == ImportRowStatus.CompanyEvent);
    }

    [Fact]
    public async Task Preview_WarnsWhenOneOfTheTwoFilesIsMissing()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T2", "D2");

        (await PreviewAsync(accountId, TradesFile(Buy("V2", "Acme Inc")))).MissingFiles.ShouldHaveSingleItem().Kind.ShouldBe(FileKind.Cash);
        (await PreviewAsync(accountId, CashFile(TradePayment))).MissingFiles.ShouldHaveSingleItem().Kind.ShouldBe(FileKind.Trades);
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
