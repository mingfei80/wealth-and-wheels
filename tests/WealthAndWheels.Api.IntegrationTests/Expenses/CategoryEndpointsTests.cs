using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses.GetCategories;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>One test for the whole story, because a user can get the default list only once.</summary>
public sealed class CategoryEndpointsTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Defaults_AreAddedOnce_InOrder_AndOnlyForThisUser()
    {
        (await ListAsync(api.Alex)).TotalCount.ShouldBe(0);

        await AddDefaultsAsync(api.Alex);
        var groups = await ListAsync(api.Alex);
        groups.Items.Select(group => group.Name).ShouldBe(["Home", "Food", "Getting around", "Personal", "Family & fun", "Other"]);
        groups.Items[1].Categories.Select(category => category.Name).ShouldBe(["Groceries", "Eating out"]);
        groups.Items.Sum(group => group.Categories.Count).ShouldBe(23);

        await AddDefaultsAsync(api.Alex);
        (await ListAsync(api.Alex)).Items.Select(group => group.Id).ShouldBe(groups.Items.Select(group => group.Id));

        (await ListAsync(api.Robin)).TotalCount.ShouldBe(0);
        await AddDefaultsAsync(api.Robin);
        (await ListAsync(api.Robin)).TotalCount.ShouldBe(6);

        var page = await ListAsync(api.Alex, "?page=2&pageSize=4&sortDirection=Desc");
        page.Items.Select(group => group.Name).ShouldBe(["Food", "Home"]);
        page.TotalCount.ShouldBe(6);
    }

    [Fact]
    public async Task List_Returns400_WhenThePageIsTooLarge() =>
        (await api.Alex.GetAsync("/api/expenses/categories?pageSize=101", CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    private static async Task AddDefaultsAsync(HttpClient client) =>
        (await client.PostAsync("/api/expenses/categories/defaults", null, CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

    private static async Task<PagedList<CategoryGroupResponse>> ListAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<PagedList<CategoryGroupResponse>>($"/api/expenses/categories{query}", CancellationToken))!;
}
