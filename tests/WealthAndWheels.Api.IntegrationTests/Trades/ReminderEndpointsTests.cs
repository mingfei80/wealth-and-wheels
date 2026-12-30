using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetReminders;
using WealthAndWheels.Api.Features.Trades.GetSecurities;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own words in the text, because the data isn't reset between tests.</summary>
public sealed class ReminderEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static readonly DateOnly _today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/London")).DateTime);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ToDo_IsInOrderOfDate_WithAStatus()
    {
        foreach (var days in (int?[])[null, 8, 7, 0, -1, -30])
        {
            await AddAsync(new { text = $"Order {days}.", dueDate = days is { } count ? _today.AddDays(count) : (DateOnly?)null });
        }

        (await FindAsync("Order")).Select(item => (item.Text, item.Status)).ShouldBe(
        [
            ("Order -30.", ReminderStatus.Overdue), ("Order -1.", ReminderStatus.Overdue),
            ("Order 0.", ReminderStatus.DueSoon), ("Order 7.", ReminderStatus.DueSoon),
            ("Order 8.", ReminderStatus.Later), ("Order .", ReminderStatus.NoDate),
        ]);
    }

    [Fact]
    public async Task Done_MovesToTheArchive_AndBack()
    {
        var securityId = await AddCompanyAsync("Alder plc");
        await AddAsync(new { text = " Archive this ", securityId, dueDate = _today, isDateGuess = true, plan = "SellHalf" });
        var added = (await FindAsync("Archive")).ShouldHaveSingleItem();
        added.ShouldBe(new ReminderResponse(
            added.Id, securityId, "Alder plc", "Archive this", _today, true, ReminderPlan.SellHalf, null, ReminderStatus.DueSoon));

        await AddAsync(new { added.Id, added.Text, added.SecurityId, added.DueDate, comment = " Sold ", isDone = true });

        (await FindAsync("Archive")).ShouldBeEmpty();
        (await FindAsync("Archive", isDone: true)).ShouldHaveSingleItem()
            .ShouldBe(added with { IsDateGuess = false, Plan = null, Comment = "Sold", Status = ReminderStatus.Done });

        await AddAsync(new { added.Id, added.Text });

        (await FindAsync("Archive", isDone: true)).ShouldBeEmpty();
        (await FindAsync("Archive")).ShouldHaveSingleItem()
            .ShouldBe(new ReminderResponse(added.Id, null, null, "Archive this", null, false, null, null, ReminderStatus.NoDate));
    }

    [Fact]
    public async Task Archive_StartsWithTheLatestDate()
    {
        foreach (var days in (int?[])[null, -5, -1])
        {
            await AddAsync(new { text = $"Past {days}.", dueDate = days is { } count ? _today.AddDays(count) : (DateOnly?)null, isDone = true });
        }

        (await FindAsync("Past", isDone: true)).Select(item => item.Text).ShouldBe(["Past -1.", "Past -5.", "Past ."]);
    }

    [Fact]
    public async Task Save_Returns400_ForInvalidValues()
    {
        object[] requests =
        [
            new { text = " " }, new { text = new string('a', 501) }, new { text = "a", comment = new string('a', 501) },
            new { text = "a", isDateGuess = true }, new { text = "a", dueDate = "0027-01-02" }, new { text = "a", plan = 99 },
        ];
        foreach (var request in requests)
        {
            (await SaveAsync(api.Alex, request)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, $"{request}");
        }
    }

    [Fact]
    public async Task Join_MovesTheReminders()
    {
        var keptId = await AddCompanyAsync("Beech plc");
        var copyId = await AddCompanyAsync("Beech copy");
        await AddAsync(new { text = "Join", securityId = copyId });

        (await api.Alex.PostAsJsonAsync($"/api/trades/securities/{copyId}/join", new { intoSecurityId = keptId }, CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await FindAsync("Join")).ShouldHaveSingleItem().SecurityName.ShouldBe("Beech plc");
    }

    [Fact]
    public async Task AnotherUser_CannotReadChangeOrDeleteIt_OrUseTheCompany()
    {
        var securityId = await AddCompanyAsync("Cedar plc");
        await AddAsync(new { text = "Private", securityId });
        var id = (await FindAsync("Private")).Single().Id;

        (await FindAsync("", client: api.Robin)).ShouldBeEmpty();
        (await SaveAsync(api.Robin, new { id, text = "Changed" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await SaveAsync(api.Robin, new { text = "Linked", securityId })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await DeleteAsync(api.Robin, id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await FindAsync("Private")).ShouldHaveSingleItem().SecurityId.ShouldBe(securityId);
    }

    [Fact]
    public async Task DueCount_HasWhatIsOverdueOrDueSoon()
    {
        // Only this test adds reminders for Robin.
        foreach (var (days, isDone) in (List<(int, bool)>)[(-1, false), (7, false), (8, false), (-1, true)])
        {
            (await SaveAsync(api.Robin, new { text = "Count", dueDate = _today.AddDays(days), isDone })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (await GetAsync(api.Robin)).DueCount.ShouldBe(2);
        (await GetAsync(api.Robin, isDone: true)).DueCount.ShouldBe(2);
    }

    [Fact]
    public async Task Delete_RemovesIt()
    {
        await AddAsync(new { text = "Delete" });
        var id = (await FindAsync("Delete")).Single().Id;

        (await DeleteAsync(api.Alex, id)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await FindAsync("Delete")).ShouldBeEmpty();
        (await DeleteAsync(api.Alex, id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid id) =>
        client.DeleteAsync($"/api/trades/reminders/{id}", CancellationToken);

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client, object request) =>
        client.PutAsJsonAsync("/api/trades/reminders", request, CancellationToken);

    private async Task AddAsync(object request) => (await SaveAsync(api.Alex, request)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

    private static async Task<RemindersResponse> GetAsync(HttpClient client, bool isDone = false) =>
        (await client.GetFromJsonAsync<RemindersResponse>($"/api/trades/reminders?pageSize=100&isDone={isDone}", CancellationToken))!;

    private async Task<List<ReminderResponse>> FindAsync(string text, bool isDone = false, HttpClient? client = null) =>
        [.. (await GetAsync(client ?? api.Alex, isDone)).Reminders.Items.Where(item => item.Text.StartsWith(text, StringComparison.Ordinal))];

    private async Task<Guid> AddCompanyAsync(string name)
    {
        var response = await api.Alex.PostAsJsonAsync("/api/trades/securities", new { name, quoteCurrency = "GBP" }, CancellationToken);
        return (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
    }
}
