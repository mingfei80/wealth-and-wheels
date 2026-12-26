using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.PreviewImport;
using static WealthAndWheels.Api.IntegrationTests.Trades.T1TestFile;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class PreviewImportTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>, IAsyncLifetime
{
    private const string Isin = "US0000000001";

    private Guid _accountId;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T1", "A1");

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Preview_ShowsNewRowsAndProblems()
    {
        var preview = await PreviewAsync(Create(
            "2025-01-01", "2025-01-31", Buy("2025-01-02", "P1", Isin, "Example"), "Card debit,2025-01-03 10:00:00,,,,,P2,,,,,-5,GBP,,"));

        preview.Rows.Select(row => (row.LineNumber, row.Status, row.Type, row.SecurityName, row.AmountGbp)).ShouldBe(
        [
            (2, ImportRowStatus.New, "Buy", "Example", -100.15m),
            (3, ImportRowStatus.Problem, null, null, null),
        ]);
        preview.Rows[1].Message.ShouldBe("The action \"Card debit\" isn't supported yet.");
        preview.Files.ShouldHaveSingleItem().PeriodEndDate.ShouldBe(new DateOnly(2025, 1, 31));
        preview.Gaps.ShouldBeEmpty();
    }

    [Fact]
    public async Task Preview_CountsAnOverlapBetweenTwoFilesOnce_ButKeepsGenuineRepeats()
    {
        var dividend = Dividend("2025-01-15", Isin, "Example");
        var deposit = Deposit("2025-01-15", "P3", 50);

        // The files are given in the wrong order on purpose.
        var preview = await PreviewAsync(
            Create("2025-01-15", "2025-02-28", dividend, dividend, deposit), Create("2025-01-01", "2025-01-15", dividend, deposit));

        preview.Rows.Select(row => row.Status).ShouldBe(
        [
            ImportRowStatus.New, ImportRowStatus.New,
            ImportRowStatus.AlreadySaved, ImportRowStatus.New, ImportRowStatus.AlreadySaved,
        ]);
    }

    [Theory]
    [InlineData("2025-02-01", 1)]
    [InlineData("2025-01-31", 0)]
    public async Task Preview_WarnsAboutAGap_WhenTheNextFileStartsAfterTheLastDay(string secondStart, int gapCount)
    {
        var preview = await PreviewAsync(
            Create("2025-01-01", "2025-01-31", Deposit("2025-01-02", "P4", 1)),
            Create(secondStart, "2025-03-01", Deposit("2025-02-02", "P5", 1)));

        preview.Gaps.Count.ShouldBe(gapCount);
    }

    [Fact]
    public async Task Preview_Returns400_WhenTheFileIsNotFromThisBroker()
    {
        var response = await SendAsync(api.Alex, _accountId, new { name = "other.csv", content = "Date,Amount\n1,2\n"u8.ToArray() });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("other.csv: This isn");
    }

    [Fact]
    public async Task Preview_Returns400_WhenTheBrokerHasNoReader()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T99", "A99");

        var response = await SendAsync(api.Alex, accountId, Create("2025-01-01", "2025-01-31"));

        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("Files from T99 can");
    }

    [Fact]
    public async Task Preview_Returns400_WhenThereAreNoFiles() =>
        (await SendAsync(api.Alex, _accountId)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task AnotherUser_CannotUseTheAccount() =>
        (await SendAsync(api.Robin, _accountId, Create("2025-01-01", "2025-01-31"))).StatusCode.ShouldBe(HttpStatusCode.NotFound);

    private async Task<ImportPreviewResponse> PreviewAsync(params object[] files)
    {
        var response = await SendAsync(api.Alex, _accountId, files);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ImportPreviewResponse>(CancellationToken))!;
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid accountId, params object[] files) =>
        client.PostAsJsonAsync("/api/trades/imports/preview", new { accountId, files }, CancellationToken);
}
