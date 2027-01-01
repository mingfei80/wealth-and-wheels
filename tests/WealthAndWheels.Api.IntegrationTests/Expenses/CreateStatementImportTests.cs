using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses.CreateStatementImport;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetSpendingAccounts;
using WealthAndWheels.Api.Features.Expenses.PreviewStatementImport;
using static WealthAndWheels.Api.Features.Expenses.Entities.StatementFormat;
using static WealthAndWheels.Api.IntegrationTests.Expenses.StatementTestFile;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Each test uses its own account, because the data isn't reset between tests.</summary>
public sealed class CreateStatementImportTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private const string Shop = "02/01/2025,SHOP,DEB,,5.00";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Import_SavesTheNewPayments_AndTheDatesOfTheFile()
    {
        var accountId = await AddAccountAsync("E3");

        var savedCount = await ImportAsync(accountId, CreateFile(
            E3,
            "2024-12-01 till 2025-01-31.csv",
            [Shop, "31/12/2024,OLDER SHOP,DEB,,1.00", "03/01/2025,NO AMOUNT,DEB,,", "04/01/2025,REFUND,,2.50,"]));

        savedCount.ShouldBe(2);
        await using var dbContext = await api.OpenDatabaseAsync();
        var import = await dbContext.Set<StatementImport>().SingleAsync(import => import.SpendingAccountId == accountId, CancellationToken);
        (import.PeriodStartDate, import.PeriodEndDate).ShouldBe((new DateOnly(2024, 12, 1), new DateOnly(2025, 1, 31)));
        import.FileHash.Length.ShouldBe(64);
        (await GetImportedToDateAsync(accountId)).ShouldBe(import.PeriodEndDate);

        var payments = await GetPaymentsAsync(accountId);
        payments.ShouldAllBe(payment => payment.StatementImportId == import.Id && payment.Type == PaymentType.Spending);
        payments.Select(payment => (payment.PaymentDate, payment.Description, payment.AmountGbp, payment.SourceCategory, payment.RowHash)).ShouldBe(
        [
            (new DateOnly(2025, 1, 2), "SHOP", 5m, "DEB", FileParsing.Hash("2025-01-02|SHOP|5.00")),
            (new DateOnly(2025, 1, 4), "REFUND", -2.5m, null, FileParsing.Hash("2025-01-04|REFUND|-2.50")),
        ]);
    }

    [Fact]
    public async Task Import_SortsTheNewPayments_WithTheShopRules()
    {
        var group = new CategoryGroup { Name = "Travel", Categories = [new Category { Name = "Fuel" }] };
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.Add(group);
        dbContext.Add(new ShopRule { MatchText = "GARAGE", ShopName = "The garage", CategoryId = group.Categories[0].Id });
        dbContext.Add(new ShopRule { MatchText = "CARD BILL", Type = PaymentType.Moved });
        await dbContext.SaveChangesAsync(CancellationToken);
        var accountId = await AddAccountAsync("E3");

        await ImportAsync(accountId, CreateFile(
            E3, "made-up.csv", ["02/01/2025,Garage 12,DEB,,5.00", "03/01/2025,CARD BILL,DD,,6.00", "04/01/2025,UNKNOWN,DEB,,7.00"]));

        (await GetPaymentsAsync(accountId)).Select(payment => (payment.ShopName, payment.Type, payment.CategoryId, payment.IsSetByHand)).ShouldBe(
        [
            ("The garage", PaymentType.Spending, group.Categories[0].Id, false),
            (null, PaymentType.Moved, null, false),
            (null, PaymentType.Spending, null, false),
        ]);
    }

    [Fact]
    public async Task Import_SavesOnlyWhatIsNew_WhenFilesOverlap()
    {
        var accountId = await AddAccountAsync("E3");
        var first = CreateFile(E3, "first.csv", [Shop]);

        (await ImportAsync(accountId, first)).ShouldBe(1);
        (await ImportAsync(accountId, first)).ShouldBe(0);
        (await ImportAsync(accountId, CreateFile(E3, "second.csv", [Shop, Shop, "03/01/2025,OTHER,DEB,,1.00"]))).ShouldBe(2);
    }

    [Fact]
    public async Task Import_KeepsTheSavedPayment_WhenItsReferenceHasAnotherAmount()
    {
        var accountId = await AddAccountAsync("E1");

        (await ImportAsync(accountId, CreateFile(E1, "first.csv", ["02/01/2025,SHOP,5,,A,"]))).ShouldBe(1);
        (await ImportAsync(accountId, CreateFile(E1, "second.csv", ["02/01/2025,SHOP,99,,A,", "03/01/2025,SHOP,6,,B,"]))).ShouldBe(1);

        (await GetPaymentsAsync(accountId)).Select(payment => (payment.SourceReference, payment.AmountGbp)).ShouldBe([("A", 5m), ("B", 6m)]);
    }

    [Fact]
    public async Task Import_SavesAPaymentOnce_WhenImportsRunAtTheSameTime()
    {
        var accountId = await AddAccountAsync("E3");
        var file = CreateFile(E3, "made-up.csv", [Shop]);

        var savedCounts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => ImportAsync(accountId, file)));

        savedCounts.Sum().ShouldBe(1);
    }

    [Fact]
    public async Task Preview_WarnsAboutAGap_AfterTheLastImport()
    {
        var accountId = await AddAccountAsync("E3");
        await ImportAsync(accountId, CreateFile(E3, "2025-01-01 till 2025-01-31.csv", []));

        var response = await SendAsync(api.Alex, accountId, CreateFile(E3, "2025-03-01 till 2025-03-31.csv", []), "/preview");

        var preview = await response.Content.ReadFromJsonAsync<StatementPreviewResponse>(CancellationToken);
        preview!.Gaps.ShouldBe([new ImportGap(new DateOnly(2025, 1, 31), new DateOnly(2025, 3, 1))]);
    }

    [Fact]
    public async Task Import_Returns400_WhenTheFileIsNotForThisAccount() =>
        (await SendAsync(api.Alex, await AddAccountAsync("E1"), CreateFile(E3, "made-up.csv", [Shop]))).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task AnotherUser_CannotImportIntoTheAccount_AndHasTheirOwnReferences()
    {
        var accountId = await AddAccountAsync("E1");
        var robinsAccountId = await AddAccountAsync("E1", api.Robin);
        var file = CreateFile(E1, "made-up.csv", ["02/01/2025,SHOP,5,,SHARED,"]);

        (await ImportAsync(accountId, file)).ShouldBe(1);
        (await SendAsync(api.Robin, accountId, file)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ImportAsync(robinsAccountId, file, api.Robin)).ShouldBe(1);
        (await GetPaymentsAsync(accountId)).Count.ShouldBe(1);
    }

    private Task<Guid> AddAccountAsync(string format, HttpClient? client = null) =>
        ExpensesApiFixture.AddAccountAsync(client ?? api.Alex, $"{Guid.NewGuid()}", format);

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid spendingAccountId, object file, string path = "") =>
        client.PostAsJsonAsync($"/api/expenses/imports{path}", new { spendingAccountId, files = new[] { file } }, CancellationToken);

    private async Task<int> ImportAsync(Guid accountId, object file, HttpClient? client = null)
    {
        var response = await SendAsync(client ?? api.Alex, accountId, file);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CreateStatementImportResponse>(CancellationToken))!.SavedCount;
    }

    private async Task<DateOnly?> GetImportedToDateAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<PagedList<SpendingAccountResponse>>("/api/expenses/accounts?pageSize=100", CancellationToken))!
            .Items.Single(account => account.Id == accountId).ImportedToDate;

    private async Task<List<Payment>> GetPaymentsAsync(Guid accountId)
    {
        await using var dbContext = await api.OpenDatabaseAsync();
        return await dbContext.Set<Payment>().AsNoTracking()
            .Where(payment => payment.SpendingAccountId == accountId)
            .OrderBy(payment => payment.PaymentDate)
            .ToListAsync(CancellationToken);
    }
}
