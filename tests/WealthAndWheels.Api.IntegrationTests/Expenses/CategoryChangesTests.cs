using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetCategories;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>The data isn't reset between tests, so each test uses its own names.</summary>
public sealed class CategoryChangesTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_AddsGroupsAndCategoriesInTheLastPlace()
    {
        await AddAsync(" Create A ", " Create one ", "Create two");
        await AddAsync("Create B");

        var names = (await ListAsync()).ConvertAll(group => group.Name);
        names.IndexOf("Create B").ShouldBe(names.IndexOf("Create A") + 1);
        (await GetCategoriesAsync("Create A")).ShouldBe(["Create one", "Create two"]);
    }

    [Fact]
    public async Task Update_RenamesAndMoves_AndThePaymentsStayWithTheCategory()
    {
        var from = await AddAsync("Move from", "Move me", "Stay");
        var to = await AddAsync("Move to", "First");
        var category = from.Categories[0];
        var paymentId = await AddPaymentAsync(category.Id);

        // Only the capitals change, so the name isn't in use by another one.
        await ShouldBeAsync(HttpStatusCode.NoContent, PutAsync($"categories/{category.Id}", new { name = " move ME ", categoryGroupId = from.Id }));
        (await GetCategoriesAsync("Move from")).ShouldBe(["move ME", "Stay"]);

        await ShouldBeAsync(HttpStatusCode.NoContent, PutAsync($"categories/{category.Id}", new { name = "Moved", categoryGroupId = to.Id }));
        await ShouldBeAsync(HttpStatusCode.NoContent, PutAsync($"category-groups/{to.Id}", new { name = "Renamed" }));
        (await GetCategoriesAsync("Move from")).ShouldBe(["Stay"]);
        (await GetCategoriesAsync("Renamed")).ShouldBe(["First", "Moved"]);

        await using var dbContext = await api.OpenDatabaseAsync();
        (await dbContext.Set<Payment>().SingleAsync(payment => payment.Id == paymentId, CancellationToken)).CategoryId.ShouldBe(category.Id);
    }

    [Fact]
    public async Task NameInUseOrEmpty_Returns400_AndChangesNothing()
    {
        var group = await AddAsync("Names", "Used", "Other");
        await AddAsync("Names 2");
        var other = group.Categories[1].Id;

        foreach (var name in new[] { "used ", " ", new string('x', 101) })
        {
            await ShouldBeAsync(HttpStatusCode.BadRequest, PostAsync("categories", new { name, categoryGroupId = group.Id }));
            await ShouldBeAsync(HttpStatusCode.BadRequest, PutAsync($"categories/{other}", new { name, categoryGroupId = group.Id }));
        }

        foreach (var name in new[] { "names 2", " ", new string('x', 101) })
        {
            await ShouldBeAsync(HttpStatusCode.BadRequest, PutAsync($"category-groups/{group.Id}", new { name }));
            await ShouldBeAsync(HttpStatusCode.BadRequest, PostAsync("category-groups", new { name }));
        }

        (await GetCategoriesAsync("Names")).ShouldBe(["Used", "Other"]);
    }

    [Fact]
    public async Task Order_IsSaved_ButNotFromAPageThatIsOutOfDate()
    {
        await AddAsync("Order A", "Order 1", "Order 2", "Order 3");
        await AddAsync("Order B");
        var groups = await ListAsync();
        groups.Reverse();
        var order = groups.ConvertAll(group => (group.Id, Categories: group.Categories.Select(category => category.Id).Reverse().ToList()));

        await ShouldBeAsync(HttpStatusCode.NoContent, SaveOrderAsync(order));
        (await ListAsync()).Select(group => group.Id).ShouldBe(order.Select(group => group.Id));
        (await GetCategoriesAsync("Order A")).ShouldBe(["Order 3", "Order 2", "Order 1"]);

        await ShouldBeAsync(HttpStatusCode.BadRequest, SaveOrderAsync(order.Skip(1)));
        await ShouldBeAsync(HttpStatusCode.BadRequest, SaveOrderAsync(order.Append(order[0])));
        await ShouldBeAsync(HttpStatusCode.BadRequest, SaveOrderAsync(order.Select(group => (group.Id, group.Categories.Skip(1).ToList()))));
        await ShouldBeAsync(HttpStatusCode.BadRequest, PutAsync("categories/order", new { groups = new[] { new { id = order[0].Id } } }));
        (await GetCategoriesAsync("Order A")).ShouldBe(["Order 3", "Order 2", "Order 1"]);
    }

    [Fact]
    public async Task Join_MovesThePaymentsAndRules_AndRemovesTheCategory()
    {
        var group = await AddAsync("Join", "Removed", "Kept", "Not touched");
        var (removed, kept, other) = (group.Categories[0].Id, group.Categories[1].Id, group.Categories[2].Id);
        foreach (var category in new[] { removed, removed, kept, other })
        {
            await AddPaymentAsync(category);
        }

        await using var dbContext = await api.OpenDatabaseAsync();
        var rule = new ShopRule { MatchText = "JOINED SHOP", CategoryId = removed };
        dbContext.Add(rule);
        await dbContext.SaveChangesAsync(CancellationToken);

        (await GetCountsAsync()).ShouldBe([("Removed", 2), ("Kept", 1), ("Not touched", 1)]);
        await ShouldBeAsync(HttpStatusCode.BadRequest, PostAsync($"categories/{removed}/join", new { intoCategoryId = removed }));
        await ShouldBeAsync(HttpStatusCode.NotFound, PostAsync($"categories/{removed}/join", new { intoCategoryId = Guid.NewGuid() }));
        await ShouldBeAsync(HttpStatusCode.NoContent, PostAsync($"categories/{removed}/join", new { intoCategoryId = kept }));
        (await GetCountsAsync()).ShouldBe([("Kept", 3), ("Not touched", 1)]);
        await dbContext.Entry(rule).ReloadAsync(CancellationToken);
        rule.CategoryId.ShouldBe(kept);

        async Task<List<(string, int)>> GetCountsAsync() =>
            [.. (await ListAsync()).Single(item => item.Id == group.Id).Categories.Select(item => (item.Name, item.PaymentCount))];
    }

    [Fact]
    public async Task DeleteGroup_Works_OnlyWhenItIsEmpty()
    {
        var full = await AddAsync("Delete full", "Inside");
        var empty = await AddAsync("Delete empty");

        await ShouldBeAsync(HttpStatusCode.BadRequest, DeleteGroupAsync(full.Id));
        await ShouldBeAsync(HttpStatusCode.NoContent, DeleteGroupAsync(empty.Id));
        await ShouldBeAsync(HttpStatusCode.NotFound, DeleteGroupAsync(empty.Id));
        (await ListAsync()).Select(group => group.Name).ShouldNotContain("Delete empty");
        (await GetCategoriesAsync("Delete full")).ShouldBe(["Inside"]);
    }

    [Fact]
    public async Task AnotherUser_CannotJoinOrDelete()
    {
        var group = await AddAsync("Safe", "Safe one", "Safe two");
        var empty = await AddAsync("Safe and empty");

        await ShouldBeAsync(HttpStatusCode.NotFound, PostAsync($"categories/{group.Categories[0].Id}/join", new { intoCategoryId = group.Categories[1].Id }, api.Robin));
        await ShouldBeAsync(HttpStatusCode.NotFound, DeleteGroupAsync(empty.Id, api.Robin));
        (await GetCategoriesAsync("Safe")).ShouldBe(["Safe one", "Safe two"]);
        (await GetCategoriesAsync("Safe and empty")).ShouldBeEmpty();
    }

    [Fact]
    public async Task AnotherUser_CannotChangeThem_ButCanUseTheSameNames()
    {
        var group = await AddAsync("Mine", "My category");
        var category = group.Categories[0].Id;

        await ShouldBeAsync(HttpStatusCode.NotFound, PostAsync("categories", new { name = "Theirs", categoryGroupId = group.Id }, api.Robin));
        await ShouldBeAsync(HttpStatusCode.NotFound, PutAsync($"category-groups/{group.Id}", new { name = "Theirs" }, api.Robin));
        await ShouldBeAsync(HttpStatusCode.BadRequest, PutAsync("categories/order", new { groups = new[] { new { id = group.Id, categoryIds = new[] { category } } } }, api.Robin));
        await ShouldBeAsync(HttpStatusCode.NoContent, PostAsync("category-groups", new { name = "Mine" }, api.Robin));

        var robins = (await ListAsync(api.Robin)).Single();
        await ShouldBeAsync(HttpStatusCode.NotFound, PutAsync($"categories/{category}", new { name = "Theirs", categoryGroupId = robins.Id }, api.Robin));
        await ShouldBeAsync(HttpStatusCode.NoContent, PostAsync("categories", new { name = "My category", categoryGroupId = robins.Id }, api.Robin));
        (await GetCategoriesAsync("Mine")).ShouldBe(["My category"]);
    }

    /// <summary>Adds a group of Alex with these categories, and returns it.</summary>
    private async Task<CategoryGroupResponse> AddAsync(string name, params string[] categories)
    {
        await ShouldBeAsync(HttpStatusCode.NoContent, PostAsync("category-groups", new { name }));
        var id = (await ListAsync()).Single(group => group.Name == name.Trim()).Id;
        foreach (var category in categories)
        {
            await ShouldBeAsync(HttpStatusCode.NoContent, PostAsync("categories", new { name = category, categoryGroupId = id }));
        }

        return (await ListAsync()).Single(group => group.Id == id);
    }

    private async Task<Guid> AddPaymentAsync(Guid categoryId)
    {
        var payment = new Payment { Description = "SHOP", CategoryId = categoryId, SpendingAccountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, $"{Guid.NewGuid()}", null) };
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.Add(payment);
        await dbContext.SaveChangesAsync(CancellationToken);
        return payment.Id;
    }

    private static async Task ShouldBeAsync(HttpStatusCode status, Task<HttpResponseMessage> response) => (await response).StatusCode.ShouldBe(status);

    private Task<HttpResponseMessage> PostAsync(string path, object body, HttpClient? client = null) =>
        (client ?? api.Alex).PostAsJsonAsync($"/api/expenses/{path}", body, CancellationToken);

    private Task<HttpResponseMessage> PutAsync(string path, object body, HttpClient? client = null) =>
        (client ?? api.Alex).PutAsJsonAsync($"/api/expenses/{path}", body, CancellationToken);

    private Task<HttpResponseMessage> DeleteGroupAsync(Guid id, HttpClient? client = null) =>
        (client ?? api.Alex).DeleteAsync($"/api/expenses/category-groups/{id}", CancellationToken);

    private Task<HttpResponseMessage> SaveOrderAsync(IEnumerable<(Guid Id, List<Guid> Categories)> order) =>
        PutAsync("categories/order", new { groups = order.Select(group => new { id = group.Id, categoryIds = group.Categories }) });

    private async Task<List<string>> GetCategoriesAsync(string group) =>
        [.. (await ListAsync()).Single(item => item.Name == group).Categories.Select(category => category.Name)];

    private async Task<List<CategoryGroupResponse>> ListAsync(HttpClient? client = null) =>
        [.. (await (client ?? api.Alex).GetFromJsonAsync<PagedList<CategoryGroupResponse>>("/api/expenses/categories?pageSize=100", CancellationToken))!.Items];
}
