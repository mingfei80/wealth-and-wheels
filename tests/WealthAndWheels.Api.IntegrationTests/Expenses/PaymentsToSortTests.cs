using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetPaymentsToSort;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

public sealed class PaymentsToSortTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("SHOP A 123 TOWN", "SHOP A")]
    [InlineData("SHOP A*X1Y2Z3 SHOP A", "SHOP A")]
    [InlineData("SHOP*PART OF A NAME", "SHOP*PART OF A NAME")]
    [InlineData("SHOP123 TOWN 4", "SHOP123 TOWN")]
    [InlineData("SHOP A TOWN", "SHOP A TOWN")]
    [InlineData("THE 12 SHOPS", "THE 12 SHOPS")] // "THE" would fit other shops.
    [InlineData("12 34", "12 34")]
    public void SuggestText_StopsBeforeTheFirstNumber(string description, string expected) =>
        ShopGrouper.SuggestText(description).ShouldBe(expected);

    [Fact]
    public void Group_PutsTogether_WhatOneRuleWouldSort()
    {
        string[] descriptions = ["Shop a", "SHOP A TOWN", "AB", "SHOP A 12", "ABC 1", "SHOP B", "AB 7", "SHOP AND MORE"];

        var groups = ShopGrouper.Group(descriptions.Select(description => new Payment { Description = description }));

        groups.Select(group => string.Join(", ", group.Payments.Select(payment => payment.Description).Order(StringComparer.Ordinal)))
            .ShouldBe(["AB, AB 7", "ABC 1", "SHOP A 12, SHOP A TOWN, SHOP AND MORE, Shop a", "SHOP B"]);
        foreach (var group in groups)
        {
            var matcher = new ShopRuleMatcher([new ShopRule { MatchText = group.MatchText }]);
            group.Payments.ShouldAllBe(payment => matcher.Find(payment.Description) != null);
        }
    }

    [Fact]
    public async Task List_ShowsEachShopOnce_WithASuggestion_UntilARuleSortsIt()
    {
        var (food, fuel) = (new Category { Name = "Food" }, new Category { Name = "Fuel" });
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "To sort", null);
        await using (var dbContext = await api.OpenDatabaseAsync())
        {
            dbContext.Add(new CategoryGroup { Name = "Group", Categories = [food, fuel] });
            dbContext.AddRange(
                Create("KNOWN 1", 1, 1, "CLEAR", food), Create("KNOWN 2", 1, 1, "CLEAR", food), Create("KNOWN 3", 1, 1, "CLEAR", food),
                Create("KNOWN 4", 1, 1, "CLEAR", fuel), // 3 of 4 shops are enough.
                Create("KNOWN 1", 1, 1, "MIXED", food), Create("KNOWN 2", 1, 1, "MIXED", food), Create("KNOWN 3", 1, 1, "MIXED", fuel),
                Create("KNOWN 1", 1, 1, "ONE SHOP", food), Create("KNOWN 1", 2, 1, "ONE SHOP", food),
                Create("ALPHA 1 TOWN", 5, 10.5m, "CLEAR"), Create("ALPHA 22", 7, 20m, null), Create("ALPHA PLACE", 6, -5m, null),
                Create("BRAVO", 9, 100m, "MIXED"), Create("CHARLIE", 3, 2m, "ONE SHOP"),
                Create("MOVED", 3, 1000m, "CLEAR", type: PaymentType.Moved));
            await dbContext.SaveChangesAsync(CancellationToken);
        }

        var list = await GetAsync();
        (list.PaymentCount, list.AmountGbp, list.Shops.TotalCount).ShouldBe((5, 127.5m, 3));
        list.Shops.Items.ShouldBe(
        [
            new ShopToSortResponse("ALPHA", "ALPHA 22", new DateOnly(2025, 1, 7), 3, 25.5m, food.Id, "Food"),
            new ShopToSortResponse("BRAVO", "BRAVO", new DateOnly(2025, 1, 9), 1, 100m, null, null),
            new ShopToSortResponse("CHARLIE", "CHARLIE", new DateOnly(2025, 1, 3), 1, 2m, null, null),
        ]);

        foreach (var (query, expected) in new[]
        {
            ("sortDirection=Desc", "CBA"), ("sortBy=latestDate", "CAB"), ("sortBy=paymentCount&sortDirection=Desc", "ABC"),
            ("sortBy=amountGbp", "CAB"), ("sortBy=suggestedCategoryName", "BCA"), ("pageSize=2&page=2", "C"),
        })
        {
            string.Concat((await GetAsync(query)).Shops.Items.Select(shop => shop.MatchText[0])).ShouldBe(expected, query);
        }

        var rule = new { matchText = "ALPHA", type = "Spending", categoryId = food.Id };
        (await api.Alex.PutAsJsonAsync("/api/expenses/shop-rules", rule, CancellationToken)).EnsureSuccessStatusCode();
        list = await GetAsync();
        (list.PaymentCount, list.AmountGbp).ShouldBe((2, 102m));
        list.Shops.Items.Select(shop => shop.MatchText).ShouldBe(["BRAVO", "CHARLIE"]);

        // Another user sees none of it.
        list = await GetAsync(client: api.Robin);
        (list.PaymentCount, list.AmountGbp, list.Shops.TotalCount).ShouldBe((0, 0m, 0));

        Payment Create(string description, int day, decimal amount, string? source, Category? category = null, PaymentType type = default) => new()
        {
            SpendingAccountId = accountId,
            PaymentDate = new DateOnly(2025, 1, day),
            Description = description,
            AmountGbp = amount,
            SourceCategory = source,
            Category = category,
            Type = type,
            IsSetByHand = category is not null || type != default,
        };
    }

    private async Task<PaymentsToSortResponse> GetAsync(string query = "", HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<PaymentsToSortResponse>($"/api/expenses/payments/to-sort?{query}", CancellationToken))!;
}
