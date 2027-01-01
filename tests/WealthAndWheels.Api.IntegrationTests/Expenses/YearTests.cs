using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetYear;
using static WealthAndWheels.Api.Features.Expenses.Entities.PaymentType;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

public sealed class YearTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Year_ShowsTheSpendingByMonth_OnlyToItsOwner()
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "Made-up card", null);
        var (groceries, eatingOut, rent) = (new Category { Name = "Groceries" }, new Category { Name = "Eating out", SortOrder = 1 }, new Category { Name = "Rent" });
        await using (var dbContext = await api.OpenDatabaseAsync())
        {
            dbContext.AddRange(
                new CategoryGroup { Name = "Home", SortOrder = 1, Categories = [rent] },
                new CategoryGroup { Name = "Food", Categories = [eatingOut, groceries] },
                Create(new(2025, 11, 30), 30m, groceries), Create(new(2025, 12, 31), 50m, rent),
                Create(new(2026, 1, 1), 10m, groceries), Create(new(2026, 1, 31), 5m, groceries), Create(new(2026, 3, 1), -3m, groceries),
                Create(new(2026, 1, 2), 20m, eatingOut), Create(new(2026, 2, 3), 8m), Create(new(2026, 2, 3), 400m, type: Moved),
                Create(new(2026, 2, 3), 70m, type: Betting), Create(new(2026, 2, 3), 90m, type: Investment), Create(new(2026, 4, 30), -1000m, type: MoneyIn));
            await dbContext.SaveChangesAsync(CancellationToken);
        }

        // The last payment is in April, so the average is for 4 months.
        var year = await GetAsync("");
        (year.Year, year.FirstYear, year.LastYear).ShouldBe((2026, 2025, 2026));
        ShouldBe(year.Spending, [35m, 8m, -3m], 40m, 10m);
        year.MoneyInGbp.ShouldBe(1000m);
        ShouldBe(year.ToSort!, [0m, 8m], 8m, 2m);
        // Nothing was spent on rent in 2026, so "Home" isn't shown.
        var food = year.Groups.ShouldHaveSingleItem();
        food.Name.ShouldBe("Food");
        ShouldBe(food.Figures, [35m, 0m, -3m], 32m, 8m);
        food.Categories.Select(category => category.Name).ShouldBe(["Groceries", "Eating out"]);
        ShouldBe(food.Categories[0].Figures, [15m, 0m, -3m], 12m, 3m);

        // The first payment is in November, so the average is for 2 months. An earlier year shows the nearest one.
        foreach (var query in new[] { "?year=2025", "?year=-5" })
        {
            var first = await GetAsync(query);
            first.Year.ShouldBe(2025);
            first.Groups.Select(group => group.Name).ShouldBe(["Food", "Home"]);
            ShouldBe(first.Spending, [0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 30m, 50m], 80m, 40m);
            first.ToSort.ShouldBeNull();
        }

        (await GetAsync("?year=99999")).Year.ShouldBe(2026);

        var robin = await GetAsync("?year=2026", api.Robin);
        (robin.Groups.Count, robin.Spending.TotalGbp, robin.MoneyInGbp, robin.ToSort).ShouldBe((0, 0m, 0m, null));

        static void ShouldBe(SpendingFigures figures, decimal[] months, decimal total, decimal average)
        {
            figures.MonthsGbp.ShouldBe([.. months, .. new decimal[12 - months.Length]]);
            (figures.TotalGbp, figures.AverageGbp).ShouldBe((total, average));
        }

        Payment Create(DateOnly date, decimal amount, Category? category = null, PaymentType type = Spending) => new()
        {
            SpendingAccountId = accountId, PaymentDate = date, Description = "TEXT", AmountGbp = amount, Category = category, Type = type,
        };
    }

    private async Task<YearResponse> GetAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<YearResponse>($"/api/expenses/year{query}", CancellationToken))!;
}
