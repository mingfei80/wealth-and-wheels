using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.GetTransactions;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.PreviewImport;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own companies, because the data isn't reset between tests.</summary>
public sealed class SecurityNameTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_LetsASearchFindTheCompany_ByItsOldName()
    {
        var id = await AddCompanyAsync("Alder plc");

        (await AddNameAsync(id, " Old Alder ")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var found = await FindAsync("old ald");
        (found.Id, found.Name).ShouldBe((id, "Alder plc"));
        var name = found.OtherNames.ShouldHaveSingleItem();
        (name.Name, name.BrokerCode).ShouldBe(("Old Alder", null));
    }

    [Fact]
    public async Task Add_Returns400_WhenACompanyAlreadyHasTheName()
    {
        var id = await AddCompanyAsync("Beech One");
        await AddNameAsync(id, "Beech Once");
        await AddCompanyAsync("Beech Two");

        foreach (var name in (string[])["Beech Two", "BEECH ONCE"])
        {
            var response = await AddNameAsync(id, name);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("already a name of Beech");
        }
    }

    [Fact]
    public async Task Move_GivesTheNameToAnotherCompany_AndDeleteForgetsIt()
    {
        var firstId = await AddCompanyAsync("Cedar One");
        var secondId = await AddCompanyAsync("Cedar Two");
        await AddNameAsync(firstId, "Old Cedar");
        var nameId = (await FindAsync("Old Cedar")).OtherNames.Single().Id;

        (await MoveAsync(api.Alex, nameId, secondId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await FindAsync("Old Cedar")).Id.ShouldBe(secondId);

        (await DeleteAsync(api.Alex, nameId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SearchAsync("Old Cedar")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Preview_SuggestsACompany_ByItsOldName()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T3", "N1");
        var id = await AddCompanyAsync("Dogwood plc");
        await AddNameAsync(id, "Old Dogwood");
        var file = T3TestFile.Create(T3TestFile.Buy("B901", "Old Dogwood plc Ordinary 5p"));

        var response = await api.Alex.PostAsJsonAsync(
            "/api/trades/imports/preview", new { accountId, files = new[] { file } }, CancellationToken);

        (await response.Content.ReadFromJsonAsync<ImportPreviewResponse>(CancellationToken))!
            .UnknownCompanies.ShouldHaveSingleItem().Suggestion.ShouldBe(new CompanySuggestion(id, "Dogwood plc"));
    }

    [Fact]
    public async Task Join_MovesTransactionsAndNames_AndRemovesTheOtherCompany()
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "N2");
        var keptId = await AddCompanyAsync("Elm plc");
        var removedId = await AddCompanyAsync("Elmwood", "US0000000901");
        await AddNameAsync(removedId, "Old Elmwood");
        (await api.Alex.PostAsJsonAsync(
            "/api/trades/transactions",
            new { accountId, type = "Dividend", tradeDate = "2025-01-02", amountGbp = 5, securityId = removedId },
            CancellationToken)).EnsureSuccessStatusCode();

        (await JoinAsync(api.Alex, removedId, keptId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var company = await FindAsync("Elm");
        (company.Id, company.Name, company.Isin, company.TransactionCount).ShouldBe((keptId, "Elm plc", "US0000000901", 1));
        company.OtherNames.Select(name => name.Name).ShouldBe(["Elmwood", "Old Elmwood"]);
        (await api.Alex.GetFromJsonAsync<PagedList<TransactionResponse>>(
            $"/api/trades/transactions?accountId={accountId}", CancellationToken))!
            .Items.ShouldHaveSingleItem().SecurityName.ShouldBe("Elm plc");
    }

    [Fact]
    public async Task Join_Returns400_ForDifferentIsins_OrTheSameCompany()
    {
        var firstId = await AddCompanyAsync("Fir A", "US0000000902");
        var secondId = await AddCompanyAsync("Fir C", "US0000000903");

        (await JoinAsync(api.Alex, firstId, secondId)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await JoinAsync(api.Alex, firstId, firstId)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SearchAsync("Fir ")).Count.ShouldBe(2);
    }

    [Fact]
    public async Task AnotherUser_CannotChangeNames_OrJoin()
    {
        var id = await AddCompanyAsync("Hazel plc");
        await AddNameAsync(id, "Old Hazel");
        var nameId = (await FindAsync("Old Hazel")).OtherNames.Single().Id;
        var robinsId = await AddCompanyAsync("Robin's company", client: api.Robin);

        HttpResponseMessage[] responses =
        [
            await AddNameAsync(id, "Robin's name", api.Robin),
            await MoveAsync(api.Robin, nameId, robinsId),
            await MoveAsync(api.Alex, nameId, robinsId),
            await DeleteAsync(api.Robin, nameId),
            await JoinAsync(api.Robin, id, robinsId),
            await JoinAsync(api.Alex, id, robinsId),
        ];

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.NotFound);
        (await FindAsync("Old Hazel")).OtherNames.ShouldHaveSingleItem();
    }

    private async Task<Guid> AddCompanyAsync(string name, string? isin = null, HttpClient? client = null)
    {
        var response = await (client ?? api.Alex).PostAsJsonAsync(
            "/api/trades/securities", new { name, quoteCurrency = "GBP", isin }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }

    private Task<HttpResponseMessage> AddNameAsync(Guid id, string name, HttpClient? client = null) =>
        (client ?? api.Alex).PostAsJsonAsync($"/api/trades/securities/{id}/names", new { name }, CancellationToken);

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, Guid nameId, Guid securityId) =>
        client.PutAsJsonAsync($"/api/trades/securities/names/{nameId}", new { securityId }, CancellationToken);

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid nameId) =>
        client.DeleteAsync(new Uri($"/api/trades/securities/names/{nameId}", UriKind.Relative), CancellationToken);

    private static Task<HttpResponseMessage> JoinAsync(HttpClient client, Guid id, Guid intoSecurityId) =>
        client.PostAsJsonAsync($"/api/trades/securities/{id}/join", new { intoSecurityId }, CancellationToken);

    private async Task<SecurityResponse> FindAsync(string search) => (await SearchAsync(search)).ShouldHaveSingleItem();

    private async Task<IReadOnlyList<SecurityResponse>> SearchAsync(string search) =>
        (await api.Alex.GetFromJsonAsync<PagedList<SecurityResponse>>(
            $"/api/trades/securities?search={Uri.EscapeDataString(search)}", CancellationToken))!.Items;
}
