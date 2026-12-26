using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.GetBrokers;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class BrokerEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private readonly HttpClient _alex = api.Alex;
    private readonly HttpClient _robin = api.Robin;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_SavesTheBroker_WithAnUpperCaseCode()
    {
        (await CreateAsync(_alex, "c1", "Made-up Broker")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await GetAsync(_alex, "C1")).Name.ShouldBe("Made-up Broker");
    }

    [Theory]
    [InlineData("", "Name")]
    [InlineData("T 1", "Name")]
    [InlineData("T1", "")]
    public async Task Create_Returns400_WhenInvalid(string code, string name) =>
        (await CreateAsync(_alex, code, name)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task Create_Returns400_WhenTheCodeIsInUse_ButOnlyForTheSameUser()
    {
        await CreateAsync(_alex, "D1", "First");

        (await CreateAsync(_alex, "d1", "Second")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CreateAsync(_robin, "D1", "Robin's")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Update_RenamesTheBroker()
    {
        await CreateAsync(_alex, "R1", "Old");
        var broker = await GetAsync(_alex, "R1");

        (await UpdateAsync(_alex, broker.Id, "R1", "New")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await GetAsync(_alex, "R1")).Name.ShouldBe("New");
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeTheBroker()
    {
        await CreateAsync(_alex, "X1", "Alex's");
        var broker = await GetAsync(_alex, "X1");

        (await ListAsync(_robin)).Items.ShouldNotContain(item => item.Id == broker.Id);
        (await UpdateAsync(_robin, broker.Id, "X1", "Stolen")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(_alex, "X1")).Name.ShouldBe("Alex's");
    }

    [Fact]
    public async Task List_SortsCodesByNumber_AndPages()
    {
        await CreateAsync(_robin, "P10", "Ten");
        await CreateAsync(_robin, "P2", "Two");

        var codes = (await ListAsync(_robin)).Items.Select(broker => broker.Code).Where(code => code.StartsWith('P'));
        codes.ShouldBe(["P2", "P10"]);

        var page = await ListAsync(_robin, "page=1&pageSize=1&sortDirection=Desc");
        page.Items.ShouldHaveSingleItem().Code.ShouldBe("P10");
        page.TotalCount.ShouldBeGreaterThan(1);

        (await _robin.GetAsync("/api/trades/brokers?pageSize=101", CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, string code, string name) =>
        client.PostAsJsonAsync("/api/trades/brokers", new { code, name }, CancellationToken);

    private static Task<HttpResponseMessage> UpdateAsync(HttpClient client, Guid id, string code, string name) =>
        client.PutAsJsonAsync($"/api/trades/brokers/{id}", new { code, name }, CancellationToken);

    private static async Task<PagedList<BrokerResponse>> ListAsync(HttpClient client, string query = "pageSize=100") =>
        (await client.GetFromJsonAsync<PagedList<BrokerResponse>>($"/api/trades/brokers?{query}", CancellationToken))!;

    private static async Task<BrokerResponse> GetAsync(HttpClient client, string code) =>
        (await ListAsync(client)).Items.Single(broker => broker.Code == code);
}
