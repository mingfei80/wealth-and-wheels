using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetBrokers;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class AccountEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private readonly HttpClient _alex = api.Alex;
    private readonly HttpClient _robin = api.Robin;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_AddsSeveralAccountsToOneBroker()
    {
        var broker = await CreateBrokerAsync(_alex, "C1");

        await CreateAsync(_alex, broker.Id, "CA10");
        (await CreateAsync(_alex, broker.Id, "ca2")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var accounts = (await GetBrokerAsync(_alex, "C1")).Accounts;
        accounts.Select(account => account.Code).ShouldBe(["CA2", "CA10"]);
        accounts[0].AccountType.ShouldBe(AccountType.LifetimeIsa);
    }

    [Fact]
    public async Task Create_Returns400_WhenTheCodeIsInUse_EvenAtAnotherBroker()
    {
        var first = await CreateBrokerAsync(_alex, "D1");
        var second = await CreateBrokerAsync(_alex, "D2");
        await CreateAsync(_alex, first.Id, "DA1");

        (await CreateAsync(_alex, second.Id, "DA1")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Update_ChangesTheDetails()
    {
        var broker = await CreateBrokerAsync(_alex, "U1");
        await CreateAsync(_alex, broker.Id, "UA1");
        var account = (await GetBrokerAsync(_alex, "U1")).Accounts.Single();

        var update = await UpdateAsync(_alex, account.Id, "UA1", "Renamed");
        update.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        account = (await GetBrokerAsync(_alex, "U1")).Accounts.Single();
        account.Name.ShouldBe("Renamed");
        account.Note.ShouldBe("A note");
        account.AccountType.ShouldBe(AccountType.Isa);
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeTheAccount_OrAddOneToTheBroker()
    {
        var broker = await CreateBrokerAsync(_alex, "X1");
        await CreateAsync(_alex, broker.Id, "XA1");
        var account = (await GetBrokerAsync(_alex, "X1")).Accounts.Single();

        (await ListAsync(_robin)).SelectMany(item => item.Accounts).ShouldNotContain(item => item.Id == account.Id);
        (await UpdateAsync(_robin, account.Id, "XA1", "Stolen")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CreateAsync(_robin, broker.Id, "XA2")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await GetBrokerAsync(_alex, "X1")).Accounts.ShouldHaveSingleItem().Name.ShouldBe("Made-up account");
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, Guid brokerId, string code) =>
        client.PostAsJsonAsync(
            "/api/trades/accounts", new { brokerId, code, name = "Made-up account", accountType = "LifetimeIsa" }, CancellationToken);

    private static Task<HttpResponseMessage> UpdateAsync(HttpClient client, Guid id, string code, string name) =>
        client.PutAsJsonAsync($"/api/trades/accounts/{id}", new { code, name, accountType = "Isa", note = "A note" }, CancellationToken);

    private static async Task<BrokerResponse> CreateBrokerAsync(HttpClient client, string code)
    {
        await client.PostAsJsonAsync("/api/trades/brokers", new { code, name = "Made-up broker" }, CancellationToken);
        return await GetBrokerAsync(client, code);
    }

    private static async Task<IReadOnlyList<BrokerResponse>> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PagedList<BrokerResponse>>("/api/trades/brokers?pageSize=100", CancellationToken))!.Items;

    private static async Task<BrokerResponse> GetBrokerAsync(HttpClient client, string code) =>
        (await ListAsync(client)).Single(broker => broker.Code == code);
}
