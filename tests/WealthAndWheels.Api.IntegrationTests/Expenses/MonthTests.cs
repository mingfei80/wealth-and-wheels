using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetMonth;
using static WealthAndWheels.Api.Features.Expenses.Entities.PaymentType;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

public sealed class MonthTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Month_AddsUpTheSpending_NextToAUsualMonth()
    {
        await AddPaymentsAsync();

        var march = await GetAsync("?month=2025-03-20");

        (march.Month, march.FirstMonth, march.LastMonth).ShouldBe((new(2025, 3, 1), new(2025, 1, 1), new(2026, 3, 1)));
        // Only spending counts. January and February are the months before.
        (march.SpendingGbp, march.UsualGbp, march.UsualMonthCount, march.MoneyInGbp).ShouldBe((20m, 95m, 2, 1000m));
        march.Groups.Select(group => (group.Name, group.AmountGbp, group.UsualGbp)).ShouldBe([("Food", 13m, 45m), ("Home", 0m, 50m)]);
        // Nothing was ever spent on "Eating out" before April, so it isn't shown. Rent is, because it is usual.
        march.Groups.SelectMany(group => group.Categories).Select(category => (category.Name, category.AmountGbp, category.UsualGbp))
            .ShouldBe([("Groceries", 13m, 45m), ("Rent", 0m, 50m)]);
        march.Groups[1].Categories[0].Shops.ShouldBeEmpty();
        (march.ToSort!.AmountGbp, march.ToSort.UsualGbp, march.ToSort.Shops.Single().Name).ShouldBe((7m, 0m, "NEW PLACE"));

        // The first and the last day count, capitals don't make another shop, and a refund lowers the total.
        var shops = march.Groups[0].Categories[0].Shops;
        shops.Select(shop => (shop.Name, shop.AmountGbp)).ShouldBe([("Shop A", 15m), ("Shop B", -2m)]);
        shops[0].Payments.Select(payment => payment.PaymentDate.Day).ShouldBe([1, 31]);
        shops[0].Payments[0].ShouldBe(new MonthPaymentResponse(
            shops[0].Payments[0].Id, new DateOnly(2025, 3, 1), "TEXT", 10m, "Made-up card", "My note"));
    }

    [Theory]
    [InlineData("", "2026-03-01", 12, 1.08)] // The last month. January and February 2025 are too old for its average.
    [InlineData("?month=2030-01-01", "2026-03-01", 12, 1.08)]
    [InlineData("?month=0001-01-01", "2025-01-01", 0, null)]
    [InlineData("?month=2025-04-30", "2025-04-01", 3, 34.33)]
    public async Task Month_IsTheNearestOne_AndItsAverageUsesUpTo12MonthsBefore(string query, string month, int count, double? groceries)
    {
        await AddPaymentsAsync();

        var response = await GetAsync(query);

        (response.Month, response.UsualMonthCount).ShouldBe((DateOnly.ParseExact(month, "yyyy-MM-dd"), count));
        var usual = response.Groups.SelectMany(group => group.Categories).Single(category => category.Name == "Groceries").UsualGbp;
        (usual is { } amount ? (double?)Math.Round(amount, 2) : null).ShouldBe(groceries);
        response.UsualGbp.HasValue.ShouldBe(count > 0);
    }

    [Fact]
    public async Task AnotherUser_SeesAnEmptyMonth()
    {
        await AddPaymentsAsync();

        var month = await GetAsync("?month=2025-03-01", api.Robin);

        (month.SpendingGbp, month.UsualGbp, month.MoneyInGbp, month.Groups.Count, month.ToSort).ShouldBe((0m, null, 0m, 0, null));
        month.FirstMonth.ShouldBe(month.LastMonth);
    }

    /// <summary>The same payments for every test. They are added once, because the data isn't reset between tests.</summary>
    private async Task AddPaymentsAsync()
    {
        await using var dbContext = await api.OpenDatabaseAsync();
        if (dbContext.Set<Payment>().Any())
        {
            return;
        }

        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "Made-up card", null);
        var (groceries, eatingOut, rent) = (new Category { Name = "Groceries" }, new Category { Name = "Eating out", SortOrder = 1 }, new Category { Name = "Rent" });
        dbContext.AddRange(
            new CategoryGroup { Name = "Home", SortOrder = 1, Categories = [rent, new Category { Name = "Never used", SortOrder = 1 }] },
            new CategoryGroup { Name = "Food", Categories = [eatingOut, groceries] },
            Create("2025-01-31", 30m, groceries), Create("2025-02-01", 60m, groceries), Create("2025-02-28", 100m, rent),
            Create("2025-03-01", 10m, groceries, "Shop A", note: "My note"), Create("2025-03-31", 5m, groceries, "SHOP A"),
            Create("2025-03-15", -2m, groceries, "Shop B"), Create("2025-03-15", 7m, null, null, "NEW PLACE"),
            Create("2025-03-16", -1000m, type: MoneyIn), Create("2025-03-16", 500m, type: Moved),
            Create("2025-03-16", 50m, type: Betting), Create("2025-03-16", 2000m, type: Investment),
            Create("2025-04-01", 99m, eatingOut), Create("2026-03-05", 1m, groceries));
        await dbContext.SaveChangesAsync(CancellationToken);

        Payment Create(
            string date, decimal amount, Category? category = null, string? shop = null, string text = "TEXT", string? note = null, PaymentType type = Spending) => new()
        {
            SpendingAccountId = accountId,
            PaymentDate = DateOnly.ParseExact(date, "yyyy-MM-dd"),
            Description = text,
            ShopName = shop,
            AmountGbp = amount,
            Category = category,
            Type = type,
            Note = note,
        };
    }

    private async Task<MonthResponse> GetAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<MonthResponse>($"/api/expenses/month{query}", CancellationToken))!;
}
