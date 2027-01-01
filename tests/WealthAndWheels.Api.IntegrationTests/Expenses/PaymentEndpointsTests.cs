using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetPayments;
using static WealthAndWheels.Api.Features.Expenses.Entities.StatementFormat;
using static WealthAndWheels.Api.IntegrationTests.Expenses.StatementTestFile;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Each test uses its own account, because the data isn't reset between tests.</summary>
public sealed class PaymentEndpointsTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static readonly string[] _rows =
    [
        "02/01/2025,SHOP A PETROL,DEB,,40.00",
        "03/01/2025,SHOP A,DEB,,5.25",
        "31/01/2025,SHOP A REFUND,,2.50,",
        "01/02/2025,100% WOOL,DEB,,30.00",
    ];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_ShowsThePayments_WithTheirAccountAndTotals()
    {
        var name = $"{Guid.NewGuid()}";
        var accountId = await ImportAsync(name);

        var list = await ListAsync(accountId);

        (list.MoneyOutGbp, list.MoneyInGbp).ShouldBe((75.25m, 2.5m));
        list.Payments.Items[0].ShouldBe(new PaymentResponse(
            list.Payments.Items[0].Id, accountId, name, new DateOnly(2025, 1, 2), "SHOP A PETROL", 40m, "DEB", null, PaymentType.Spending, null, null, false, null));
        list.Payments.Items[2].AmountGbp.ShouldBe(-2.5m);
    }

    [Theory]
    [InlineData("", new[] { 40, 5.25, -2.5, 30 })]
    [InlineData("&sortDirection=Desc", new[] { 30, -2.5, 5.25, 40 })]
    [InlineData("&sortBy=amountGbp", new[] { -2.5, 5.25, 30, 40 })]
    [InlineData("&sortBy=description&sortDirection=Desc", new[] { -2.5, 40, 5.25, 30 })]
    [InlineData("&sortBy=sourceCategory", new[] { -2.5, 30, 5.25, 40 })]
    [InlineData("&sortBy=accountName", new[] { 30, -2.5, 5.25, 40 })]
    [InlineData("&fromDate=2025-01-03&toDate=2025-01-31", new[] { 5.25, -2.5 })]
    [InlineData("&search=%20shop%20a%20", new[] { 40, 5.25, -2.5 })]
    [InlineData("&search=0%25", new[] { 30.0 })]
    [InlineData("&search=nothing", new double[0])]
    public async Task List_FiltersAndSorts_AndTheTotalsFollowTheFilter(string query, double[] amounts)
    {
        var list = await ListAsync(await ImportAsync($"{Guid.NewGuid()}"), query);

        list.Payments.Items.Select(payment => (double)payment.AmountGbp).ShouldBe(amounts);
        list.Payments.TotalCount.ShouldBe(amounts.Length);
        list.MoneyOutGbp.ShouldBe((decimal)amounts.Where(amount => amount > 0).Sum());
        list.MoneyInGbp.ShouldBe((decimal)-amounts.Where(amount => amount < 0).Sum());
    }

    [Fact]
    public async Task List_ShowsFiltersAndSorts_ByShopTypeAndCategory()
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, $"{Guid.NewGuid()}", null);
        var category = new Category { Name = "Drinks" };
        Payment Create(int day, string? shopName, PaymentType type, Category? itsCategory = null) => new()
        {
            SpendingAccountId = accountId,
            PaymentDate = new DateOnly(2025, 1, day),
            Description = $"TEXT {day}",
            AmountGbp = day,
            ShopName = shopName,
            Type = type,
            Category = itsCategory,
        };
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.Add(new CategoryGroup { Name = "Drinks", Categories = [category] });
        dbContext.AddRange(
            Create(1, "Zoo", PaymentType.Spending, category),
            Create(2, null, PaymentType.Spending),
            Create(3, "Alpha", PaymentType.Moved),
            Create(4, null, PaymentType.MoneyIn));
        await dbContext.SaveChangesAsync(CancellationToken);

        var first = (await ListAsync(accountId)).Payments.Items[0];
        (first.ShopName, first.Type, first.CategoryId, first.CategoryName).ShouldBe(("Zoo", PaymentType.Spending, category.Id, "Drinks"));
        foreach (var (query, days) in new (string, int[])[]
        {
            ("&type=Spending", [1, 2]), ("&type=Moved", [3]), ($"&categoryId={category.Id}", [1]), ("&isToSort=true", [2]),
            ("&search=alph", [3]), ("&sortBy=shopName", [3, 2, 4, 1]), ("&sortBy=type", [4, 3, 2, 1]),
            ("&sortBy=categoryName&sortDirection=Desc", [1, 4, 3, 2]),
        })
        {
            (await ListAsync(accountId, query)).Payments.Items.Select(payment => payment.PaymentDate.Day).ShouldBe(days, query);
        }
    }

    [Fact]
    public async Task List_Pages_AndTheTotalsAreOfEveryPage()
    {
        var list = await ListAsync(await ImportAsync($"{Guid.NewGuid()}"), "&page=2&pageSize=3");

        list.Payments.Items.ShouldHaveSingleItem().AmountGbp.ShouldBe(30m);
        list.Payments.TotalCount.ShouldBe(4);
        list.MoneyOutGbp.ShouldBe(75.25m);
    }

    [Fact]
    public async Task List_Returns400_WhenThePageIsTooLarge() =>
        (await api.Alex.GetAsync("/api/expenses/payments?pageSize=101", CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task AnotherUser_CannotSeeThePaymentsOrTheirTotals()
    {
        var accountId = await ImportAsync($"{Guid.NewGuid()}");

        foreach (var address in new[] { $"/api/expenses/payments?spendingAccountId={accountId}", "/api/expenses/payments" })
        {
            var list = await api.Robin.GetFromJsonAsync<PaymentPageResponse>(address, CancellationToken);
            list!.Payments.Items.ShouldBeEmpty();
            (list.Payments.TotalCount, list.MoneyOutGbp, list.MoneyInGbp).ShouldBe((0, 0m, 0m));
        }
    }

    /// <summary>Saves the rows above in a new account of Alex, and returns its id.</summary>
    private async Task<Guid> ImportAsync(string accountName)
    {
        var spendingAccountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, accountName, "E3");
        var files = new[] { CreateFile(E3, "made-up.csv", _rows) };
        var response = await api.Alex.PostAsJsonAsync("/api/expenses/imports", new { spendingAccountId, files }, CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return spendingAccountId;
    }

    private async Task<PaymentPageResponse> ListAsync(Guid accountId, string query = "") =>
        (await api.Alex.GetFromJsonAsync<PaymentPageResponse>(
            $"/api/expenses/payments?spendingAccountId={accountId}{query}", CancellationToken))!;
}
