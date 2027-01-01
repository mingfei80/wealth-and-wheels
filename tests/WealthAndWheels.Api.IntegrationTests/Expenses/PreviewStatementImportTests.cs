using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Importing;
using WealthAndWheels.Api.Features.Expenses.PreviewStatementImport;
using static WealthAndWheels.Api.Features.Expenses.Entities.StatementFormat;
using static WealthAndWheels.Api.IntegrationTests.Expenses.StatementTestFile;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Each test uses its own account, because the data isn't reset between tests.</summary>
public sealed class PreviewStatementImportTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private const string Shop = "02/01/2025,SHOP,DEB,,5.00";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_ShowsEveryRow()
    {
        var preview = await PreviewAsync("E3", CreateFile(
            E3,
            "2024-12-01 till 2025-01-31.csv",
            [Shop, "31/12/2024,OLDER SHOP,DEB,,1.00", "03/01/2025,NO AMOUNT,DEB,,", "04/01/2025,REFUND,,2.50,"]));

        preview.Rows.Select(row => (row.LineNumber, row.Status, row.PaymentDate, row.Description, row.AmountGbp)).ShouldBe(
        [
            (2, PaymentRowStatus.New, new DateOnly(2025, 1, 2), "SHOP", 5m),
            (3, PaymentRowStatus.TooEarly, new DateOnly(2024, 12, 31), "OLDER SHOP", 1m),
            (4, PaymentRowStatus.Problem, null, null, null),
            (5, PaymentRowStatus.New, new DateOnly(2025, 1, 4), "REFUND", -2.5m),
        ]);
        preview.Rows[2].Message.ShouldBe("The row needs either a credit amount or a debit amount.");
    }

    [Fact]
    public async Task Preview_ComparesWithWhatIsSaved_AndSavesNothing()
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "Saved", "E3");
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.Add(new Payment { SpendingAccountId = accountId, Description = "SHOP", RowHash = FileParsing.Hash("2025-01-02|SHOP|5.00") });
        await dbContext.SaveChangesAsync(CancellationToken);

        // Two equal payments on one day are both real. Only one of them is saved.
        var preview = await PreviewAsync(accountId, CreateFile(E3, "made-up.csv", [Shop, Shop]));

        preview.Rows.Select(row => row.Status).ShouldBe([PaymentRowStatus.AlreadySaved, PaymentRowStatus.New]);
        (await dbContext.Set<Payment>().CountAsync(payment => payment.SpendingAccountId == accountId, CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Preview_CountsAPaymentInTwoFilesOnce()
    {
        // The files are given in the wrong order on purpose.
        var preview = await PreviewAsync(
            "E3",
            CreateFile(E3, "2025-01-02 till 2025-02-28.csv", [Shop, Shop]),
            CreateFile(E3, "2025-01-01 till 2025-01-02.csv", [Shop]));

        preview.Rows.Select(row => row.Status).ShouldBe([PaymentRowStatus.New, PaymentRowStatus.AlreadySaved, PaymentRowStatus.New]);
    }

    [Fact]
    public async Task Preview_ComparesReferences_WhenTheFormatHasThem()
    {
        var preview = await PreviewAsync("E1", CreateFile(
            E1, "made-up.csv", ["02/01/2025,SHOP,5,,A,", "02/01/2025,SHOP,5,,B,", "02/01/2025,RENAMED,5,,A,", "02/01/2025,SHOP,6,,A,"]));

        preview.Rows.Select(row => row.Status).ShouldBe(
            [PaymentRowStatus.New, PaymentRowStatus.New, PaymentRowStatus.AlreadySaved, PaymentRowStatus.Problem]);
        preview.Rows[3].Message.ShouldBe("Already saved with another date or amount. The saved one is kept.");
    }

    [Theory]
    [InlineData("E1", "made-up.csv: This isn")]
    [InlineData("E4", "Files can")]
    [InlineData(null, "Files can")]
    public async Task Preview_Returns400_WhenTheFileIsNotForThisAccount(string? accountFormat, string message)
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, $"{Guid.NewGuid()}", accountFormat);

        var response = await SendAsync(api.Alex, accountId, CreateFile(E3, "made-up.csv", [Shop]));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain(message);
        (await SendAsync(api.Alex, accountId)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AnotherUser_CannotUseTheAccount()
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "Private", "E3");

        (await SendAsync(api.Robin, accountId, CreateFile(E3, "made-up.csv", [Shop]))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<StatementPreviewResponse> PreviewAsync(string format, params object[] files) =>
        await PreviewAsync(await ExpensesApiFixture.AddAccountAsync(api.Alex, $"{Guid.NewGuid()}", format), files);

    private async Task<StatementPreviewResponse> PreviewAsync(Guid accountId, params object[] files)
    {
        var response = await SendAsync(api.Alex, accountId, files);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<StatementPreviewResponse>(CancellationToken))!;
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid spendingAccountId, params object[] files) =>
        client.PostAsJsonAsync("/api/expenses/imports/preview", new { spendingAccountId, files }, CancellationToken);
}
