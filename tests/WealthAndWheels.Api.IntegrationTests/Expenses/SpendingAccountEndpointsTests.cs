using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetSpendingAccounts;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

public sealed class SpendingAccountEndpointsTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private readonly HttpClient _alex = api.Alex;
    private readonly HttpClient _robin = api.Robin;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_AddsTheAccount()
    {
        var response = await CreateAsync(_alex, " Create card ", "CreditCard", "E1", " A note ");
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var account = await GetAsync(_alex, "Create card");
        account.AccountType.ShouldBe(SpendingAccountType.CreditCard);
        account.FileFormat.ShouldBe(StatementFormat.E1);
        account.Note.ShouldBe("A note");
    }

    [Fact]
    public async Task Create_AddsCashWithoutAFileFormat()
    {
        (await CreateAsync(_alex, "Create cash", "Cash", null, " ")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var account = await GetAsync(_alex, "Create cash");
        account.FileFormat.ShouldBeNull();
        account.Note.ShouldBeNull();
    }

    [Theory]
    [InlineData("", "Bank", "E3")]
    [InlineData("  ", "Bank", "E3")]
    [InlineData("Invalid bank", "Bank", null)]
    [InlineData("Invalid bank", "Bank", "E99")]
    [InlineData("Invalid bank", "Shop", "E3")]
    [InlineData("Invalid bank", "Cash", "E3")]
    public async Task Create_Returns400_WhenTheDetailsAreWrong(string name, string accountType, string? fileFormat)
    {
        (await CreateAsync(_alex, name, accountType, fileFormat)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        (await ListAsync(_alex)).ShouldNotContain(account => account.Name.Trim() == name.Trim());
    }

    [Fact]
    public async Task Create_Returns400_WhenTheNameIsInUse_ButNotByAnotherUser()
    {
        await CreateAsync(_alex, "Same name");

        (await CreateAsync(_alex, "same NAME ")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CreateAsync(_robin, "Same name")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Update_ChangesTheDetails()
    {
        await CreateAsync(_alex, "Update before");
        await CreateAsync(_alex, "Update other");
        var id = (await GetAsync(_alex, "Update before")).Id;

        (await UpdateAsync(_alex, id, "update BEFORE")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await UpdateAsync(_alex, id, "Update other")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await UpdateAsync(_alex, id, "Update after")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var account = await GetAsync(_alex, "Update after");
        account.Id.ShouldBe(id);
        account.AccountType.ShouldBe(SpendingAccountType.Wallet);
        account.FileFormat.ShouldBe(StatementFormat.E4);
    }

    [Fact]
    public async Task List_SortsAndPages()
    {
        await CreateAsync(_robin, "List B", "Bank", "E3");
        await CreateAsync(_robin, "List A", "Wallet", "E4");

        (await ListAsync(_robin)).Select(account => account.Name).Where(IsListed).ShouldBe(["List A", "List B"]);
        (await ListAsync(_robin, "&sortDirection=Desc")).Select(account => account.Name).Where(IsListed).ShouldBe(["List B", "List A"]);
        (await ListAsync(_robin, "&sortBy=accountType")).Select(account => account.Name).Where(IsListed).ShouldBe(["List B", "List A"]);

        var page = await _robin.GetFromJsonAsync<PagedList<SpendingAccountResponse>>(
            "/api/expenses/accounts?page=2&pageSize=1", CancellationToken);
        page!.Items.Count.ShouldBe(1);
        page.TotalCount.ShouldBeGreaterThanOrEqualTo(2);

        static bool IsListed(string name) => name.StartsWith("List ", StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeTheAccount()
    {
        await CreateAsync(_alex, "Private card");
        var id = (await GetAsync(_alex, "Private card")).Id;

        (await ListAsync(_robin)).ShouldNotContain(account => account.Id == id);
        (await UpdateAsync(_robin, id, "Stolen")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await GetAsync(_alex, "Private card")).Id.ShouldBe(id);
    }

    private static Task<HttpResponseMessage> CreateAsync(
        HttpClient client, string name, string accountType = "CreditCard", string? fileFormat = "E1", string? note = null) =>
        client.PostAsJsonAsync("/api/expenses/accounts", new { name, accountType, fileFormat, note }, CancellationToken);

    private static Task<HttpResponseMessage> UpdateAsync(HttpClient client, Guid id, string name) =>
        client.PutAsJsonAsync($"/api/expenses/accounts/{id}", new { name, accountType = "Wallet", fileFormat = "E4" }, CancellationToken);

    private static async Task<IReadOnlyList<SpendingAccountResponse>> ListAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<PagedList<SpendingAccountResponse>>(
            $"/api/expenses/accounts?pageSize=100{query}", CancellationToken))!.Items;

    private static async Task<SpendingAccountResponse> GetAsync(HttpClient client, string name) =>
        (await ListAsync(client)).Single(account => account.Name == name);
}
