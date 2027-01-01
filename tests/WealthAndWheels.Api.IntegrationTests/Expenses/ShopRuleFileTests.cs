using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.LoadShopRules;
using WealthAndWheels.Api.Features.Expenses.PreviewShopRules;
using static WealthAndWheels.Api.Features.Expenses.Sorting.ShopRuleRowStatus;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>The data isn't reset between tests, so each test uses its own shop and category names.</summary>
public sealed class ShopRuleFileTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private const string Header = "Contains,Shop,Type,Category,Note";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_SaysWhatEachRowWouldDo_AndSavesNothing()
    {
        var food = await AddCategoryAsync("Alpha food");
        await AddAsync(
            new ShopRule { MatchText = "ALPHA SAME", ShopName = "Same", CategoryId = food },
            new ShopRule { MatchText = "ALPHA OTHER", ShopName = "Old name", CategoryId = food });

        var rows = (await ReadAsync<List<ShopRulePreviewRow>>(await SendAsync(
            "/preview",
            " Alpha   new , New ,money IN,,",
            "alpha same,Same,Spending,ALPHA FOOD,a note",
            "ALPHA OTHER,,Spending,Alpha food,",
            "ALPHA LATER,Later,,,",
            "ALPHA NEW,Again,Moved,,",
            "ALPHA A,,Lost,,",
            "ALPHA B,,3,,",
            "ALPHA C,,Spending,Alpha drinks,",
            "ALPHA D,,Spending,,",
            "ALPHA E,,Moved,Alpha food,",
            "*,,Moved,,")))!;

        rows[0].ShouldBe(new ShopRulePreviewRow(2, New, null, "Alpha new", "New", "money IN", null));
        rows.Select(row => (row.Status, row.Message)).ShouldBe(
        [
            (New, null), (Unchanged, null), (Changed, null), (Skipped, null),
            (Problem, "Line 2 has the same text."),
            (Problem, "There is no type \"Lost\"."),
            (Problem, "There is no type \"3\"."),
            (Problem, "There is no category \"Alpha drinks\"."),
            (Problem, "Choose a category for spending. The other types have none."),
            (Problem, "Choose a category for spending. The other types have none."),
            (Problem, "Use at least 2 letters or digits."),
        ]);
        (await GetRulesAsync("ALPHA")).Select(rule => rule.ShopName).ShouldBe(["Old name", "Same"]);
    }

    [Fact]
    public async Task Load_AddsAndChangesRules_AndSortsTheSavedPayments()
    {
        var food = await AddCategoryAsync("Bravo food");
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "Bravo", null);
        await AddAsync(
            new Payment { SpendingAccountId = accountId, Description = "BRAVO SHOP 1" },
            new Payment { SpendingAccountId = accountId, Description = "BRAVO TRAIN 2" },
            new ShopRule { MatchText = "BRAVO SHOP", ShopName = "Old name", Type = PaymentType.Betting },
            new ShopRule { MatchText = "BRAVO NOT IN THE FILE", Type = PaymentType.Moved });
        string[] lines = ["BRAVO SHOP,Shop,Spending,Bravo food,", "BRAVO TRAIN,Train,Moved,,", "BRAVO WRONG,,Lost,,", "BRAVO LATER,,,,"];

        (await LoadAsync(lines)).ShouldBe(new LoadShopRulesResponse(1, 1));
        (await LoadAsync(lines)).ShouldBe(new LoadShopRulesResponse(0, 0));

        (await GetRulesAsync("BRAVO")).Select(rule => (rule.MatchText, rule.ShopName, rule.Type, rule.CategoryId)).ShouldBe(
        [
            ("BRAVO NOT IN THE FILE", null, PaymentType.Moved, null),
            ("BRAVO SHOP", "Shop", PaymentType.Spending, food),
            ("BRAVO TRAIN", "Train", PaymentType.Moved, null),
        ]);
        await using var dbContext = await api.OpenDatabaseAsync();
        var payments = await dbContext.Set<Payment>().Where(payment => payment.SpendingAccountId == accountId)
            .OrderBy(payment => payment.Description).ToListAsync(CancellationToken);
        payments.Select(payment => (payment.ShopName, payment.Type, payment.CategoryId)).ShouldBe(
            [("Shop", PaymentType.Spending, food), ("Train", PaymentType.Moved, null)]);
    }

    [Fact]
    public async Task AFileThatCantBeRead_Returns400()
    {
        foreach (var content in new[] { "", "Contains,Shop,Type\nCHARLIE,,Moved", $"{Header}\nCHARLIE,,Moved", $"{Header}\n\"CHARLIE,,Moved,,", "no rules" })
        {
            foreach (var path in new[] { "", "/preview" })
            {
                (await PostAsync(path, content, api.Alex)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, content);
            }
        }

        (await GetRulesAsync("CHARLIE")).ShouldBeEmpty();
    }

    [Fact]
    public async Task AnotherUser_GetsTheirOwnRules_AndCannotUseTheCategory()
    {
        await AddCategoryAsync("Delta food");
        string[] lines = ["DELTA,Mine,Spending,Delta food,", "DELTA TRAIN,Train,Moved,,"];
        (await LoadAsync(lines)).ShouldBe(new LoadShopRulesResponse(2, 0));

        var response = await PostAsync("", string.Join('\n', [Header, .. lines]), api.Robin);

        (await ReadAsync<LoadShopRulesResponse>(response)).ShouldBe(new LoadShopRulesResponse(1, 0));
        (await GetRulesAsync("DELTA")).Select(rule => rule.ShopName).ShouldBe(["Mine", "Train"]);
    }

    private async Task<Guid> AddCategoryAsync(string name)
    {
        var category = new Category { Name = name };
        await AddAsync(new CategoryGroup { Name = name, Categories = [category] });
        return category.Id;
    }

    private async Task AddAsync(params object[] entities)
    {
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.AddRange(entities);
        await dbContext.SaveChangesAsync(CancellationToken);
    }

    private async Task<List<ShopRule>> GetRulesAsync(string text)
    {
        await using var dbContext = await api.OpenDatabaseAsync();
        return await dbContext.Set<ShopRule>().Where(rule => rule.MatchText.StartsWith(text))
            .OrderBy(rule => rule.MatchText).ToListAsync(CancellationToken);
    }

    private async Task<LoadShopRulesResponse?> LoadAsync(string[] lines) => await ReadAsync<LoadShopRulesResponse>(await SendAsync("", lines));

    private Task<HttpResponseMessage> SendAsync(string path, params string[] lines) =>
        PostAsync(path, string.Join('\n', [Header, .. lines]), api.Alex);

    private static Task<HttpResponseMessage> PostAsync(string path, string content, HttpClient client) => client.PostAsJsonAsync(
        $"/api/expenses/shop-rules/file{path}", new { file = new { name = "rules.csv", content = Encoding.UTF8.GetBytes(content) } }, CancellationToken);

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<T>(CancellationToken);
    }
}
