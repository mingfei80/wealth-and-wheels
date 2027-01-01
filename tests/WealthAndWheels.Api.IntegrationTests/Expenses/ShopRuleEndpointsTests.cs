using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetShopRules;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>A rule sorts every payment, and the data isn't reset between tests. So each test uses its own shop names.</summary>
public sealed class ShopRuleEndpointsTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EachChange_SortsTheSavedPaymentsAgain_ButNotOneSetByHand()
    {
        var (food, fuel) = (await AddCategoryAsync(), await AddCategoryAsync());
        await AddPaymentsAsync("ALPHA STORE 1", "ALPHA PETROL 2", "ALPHA BY HAND");

        await SaveAsync(new { matchText = " alpha ", shopName = " Alpha ", type = "Spending", categoryId = food });
        await ShouldBeSortedAsync(("Alpha", PaymentType.Spending, food), ("Alpha", PaymentType.Spending, food));

        await SaveAsync(new { matchText = "Alpha   Petrol", shopName = " ", type = "Moved" });
        await ShouldBeSortedAsync(("Alpha", PaymentType.Spending, food), (null, PaymentType.Moved, null));

        // All values are replaced, and the same text in capitals isn't "in use" by another rule.
        var rules = await ListAsync("search=alpha");
        await SaveAsync(new { id = rules[0].Id, matchText = "ALPHA", shopName = "New name", type = "Spending", categoryId = fuel });
        await ShouldBeSortedAsync(("New name", PaymentType.Spending, fuel), (null, PaymentType.Moved, null));

        (await DeleteAsync(rules[1].Id)).ShouldBe(HttpStatusCode.NoContent);
        await ShouldBeSortedAsync(("New name", PaymentType.Spending, fuel), ("New name", PaymentType.Spending, fuel));

        (await DeleteAsync(rules[0].Id)).ShouldBe(HttpStatusCode.NoContent);
        await ShouldBeSortedAsync((null, PaymentType.Spending, null), (null, PaymentType.Spending, null));
        (await DeleteAsync(rules[0].Id)).ShouldBe(HttpStatusCode.NotFound);

        // The last payment is the one set by hand, and it never changes.
        async Task ShouldBeSortedAsync(params (string?, PaymentType, Guid?)[] expected) =>
            (await GetPaymentsAsync("ALPHA")).Select(payment => (payment.ShopName, payment.Type, payment.CategoryId))
                .ShouldBe([.. expected, (null, PaymentType.Spending, null)]);
    }

    [Fact]
    public async Task List_ShowsHowManyPaymentsARuleSorts_AndSortsSearchesAndPages()
    {
        var category = await AddCategoryAsync("Bravo category");
        await AddPaymentsAsync("BRAVO X", "BRAVO X", "bravo x", "BRAVO Y 1", "TOWN BRAVO Y", "BRAVO X BY HAND");
        await SaveAsync(new { matchText = "BRAVO X", shopName = "Zulu", type = "Spending", categoryId = category });
        await SaveAsync(new { matchText = "BRAVO Y", shopName = "Yankee", type = "Betting" });
        await SaveAsync(new { matchText = "BRAVO Z", type = "MoneyIn" });

        var rules = await ListAsync("search=%20bravo%20");
        rules[0].ShouldBe(new ShopRuleResponse(rules[0].Id, "BRAVO X", "Zulu", PaymentType.Spending, category, "Bravo category", 3));
        rules.Select(rule => rule.PaymentCount).ShouldBe([3, 2, 0]);

        foreach (var (query, expected) in new[]
        {
            ("search=bravo&sortDirection=Desc", "ZYX"), ("search=bravo&sortBy=shopName", "ZYX"), ("search=bravo&sortBy=type", "XZY"),
            ("search=bravo&sortBy=categoryName&sortDirection=Desc", "XYZ"), ("search=bravo&sortBy=paymentCount", "ZYX"),
            ("search=zulu", "X"), ("search=bravo%20cat", "X"), ("search=bravo&pageSize=2&page=2", "Z"), ("search=nothing", ""),
        })
        {
            string.Concat((await ListAsync(query)).Select(rule => rule.MatchText[^1])).ShouldBe(expected, query);
        }
    }

    [Fact]
    public async Task Save_Returns400_WhenTheRuleIsNotComplete_AndSavesNothing()
    {
        var categoryId = await AddCategoryAsync();
        await SaveAsync(new { matchText = "CHARLIE SHOP", type = "Moved" });

        foreach (var text in new[] { null, " ", "C", "*-*", $"CHARLIE {new string('x', 93)}", "charlie   shop" })
        {
            (await PutAsync(new { matchText = text, type = "Spending", categoryId })).ShouldBe(HttpStatusCode.BadRequest, text);
        }

        (await PutAsync(new { matchText = "CHARLIE 2", type = "Spending" })).ShouldBe(HttpStatusCode.BadRequest);
        (await PutAsync(new { matchText = "CHARLIE 2", type = "Moved", categoryId })).ShouldBe(HttpStatusCode.BadRequest);
        (await PutAsync(new { matchText = "CHARLIE 2", type = 9 })).ShouldBe(HttpStatusCode.BadRequest);
        (await PutAsync(new { matchText = "CHARLIE 2", type = "Moved", shopName = new string('x', 101) })).ShouldBe(HttpStatusCode.BadRequest);
        (await ListAsync("search=charlie")).ShouldHaveSingleItem().Type.ShouldBe(PaymentType.Moved);
    }

    [Fact]
    public async Task AnotherUser_CannotSeeOrChangeTheRule_AndTheirRulesSortOnlyTheirPayments()
    {
        var categoryId = await AddCategoryAsync();
        await AddPaymentsAsync("DELTA");
        await SaveAsync(new { matchText = "DELTA", shopName = "Mine", type = "Spending", categoryId });
        var rule = (await ListAsync("search=delta")).Single();

        (await PutAsync(new { id = rule.Id, matchText = "DELTA", type = "Moved" }, api.Robin)).ShouldBe(HttpStatusCode.NotFound);
        (await PutAsync(new { matchText = "DELTA", type = "Spending", categoryId }, api.Robin)).ShouldBe(HttpStatusCode.NotFound);
        (await DeleteAsync(rule.Id, api.Robin)).ShouldBe(HttpStatusCode.NotFound);
        (await PutAsync(new { matchText = "delta", type = "Moved" }, api.Robin)).ShouldBe(HttpStatusCode.NoContent);

        (await ListAsync("search=delta", api.Robin)).ShouldHaveSingleItem().PaymentCount.ShouldBe(0);
        (await ListAsync("search=delta")).ShouldBe([rule]);
        (await GetPaymentsAsync("DELTA")).Single().ShopName.ShouldBe("Mine");
    }

    [Fact]
    public async Task ImportsAndChanges_WaitForEachOther_SoNothingIsMissed()
    {
        var spendingAccountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, "Echo", "E3");
        var files = new[] { StatementTestFile.CreateFile(StatementFormat.E3, "echo.csv", ["02/01/2025,ECHO SHOP,DEB,,5.00"]) };
        Task[] calls;
        using (await PaymentLock.EnterAsync(CancellationToken))
        {
            calls =
            [
                api.Alex.PostAsJsonAsync("/api/expenses/imports", new { spendingAccountId, files }, CancellationToken),
                SaveAsync(new { matchText = "ECHO", type = "Moved" }),
                DeleteAsync(Guid.NewGuid()),
                api.Alex.PutAsJsonAsync($"/api/expenses/payments/{Guid.NewGuid()}", new { isSetByHand = true, type = "Moved" }, CancellationToken),
                api.Alex.PostAsJsonAsync("/api/expenses/shop-rules/file", new { file = new { name = "a.csv", content = "not rules"u8.ToArray() } }, CancellationToken),
                api.Alex.PostAsJsonAsync($"/api/expenses/categories/{Guid.NewGuid()}/join", new { intoCategoryId = Guid.NewGuid() }, CancellationToken),
            ];
            await Should.ThrowAsync<TimeoutException>(Task.WhenAny(calls).WaitAsync(TimeSpan.FromSeconds(1), CancellationToken));
        }

        await Task.WhenAll(calls);
        (await GetPaymentsAsync("ECHO")).Single().Type.ShouldBe(PaymentType.Moved);
    }

    private async Task<Guid> AddCategoryAsync(string? name = null)
    {
        var category = new Category { Name = name ?? $"{Guid.NewGuid()}" };
        await AddAsync(new CategoryGroup { Name = $"{Guid.NewGuid()}", Categories = [category] });
        return category.Id;
    }

    private async Task AddPaymentsAsync(params string[] descriptions)
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, $"{Guid.NewGuid()}", null);
        await AddAsync([.. descriptions.Select((description, index) => new Payment
        {
            SpendingAccountId = accountId,
            PaymentDate = new DateOnly(2025, 1, 1).AddDays(index),
            Description = description,
            IsSetByHand = description.Contains("BY HAND", StringComparison.Ordinal),
        })]);
    }

    private async Task AddAsync(params object[] entities)
    {
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.AddRange(entities);
        await dbContext.SaveChangesAsync(CancellationToken);
    }

    private async Task<List<Payment>> GetPaymentsAsync(string search)
    {
        await using var dbContext = await api.OpenDatabaseAsync();
        return await dbContext.Set<Payment>().Where(payment => payment.Description.Contains(search))
            .OrderBy(payment => payment.PaymentDate).ToListAsync(CancellationToken);
    }

    private async Task<IReadOnlyList<ShopRuleResponse>> ListAsync(string query, HttpClient? client = null) =>
        (await (client ?? api.Alex).GetFromJsonAsync<PagedList<ShopRuleResponse>>($"/api/expenses/shop-rules?{query}", CancellationToken))!.Items;

    private async Task SaveAsync(object rule) => (await PutAsync(rule)).ShouldBe(HttpStatusCode.NoContent);

    private async Task<HttpStatusCode> PutAsync(object rule, HttpClient? client = null) =>
        (await (client ?? api.Alex).PutAsJsonAsync("/api/expenses/shop-rules", rule, CancellationToken)).StatusCode;

    private async Task<HttpStatusCode> DeleteAsync(Guid id, HttpClient? client = null) =>
        (await (client ?? api.Alex).DeleteAsync($"/api/expenses/shop-rules/{id}", CancellationToken)).StatusCode;
}
