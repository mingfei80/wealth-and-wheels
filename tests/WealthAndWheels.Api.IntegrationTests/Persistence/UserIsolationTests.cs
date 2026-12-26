using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Persistence;

[Collection(SqlServerFixture.SharedDatabase)]
public sealed class UserIsolationTests(SqlServerFixture database) : IAsyncLifetime
{
    private const string UserA = "user-a";
    private const string UserB = "user-b";

    public async ValueTask InitializeAsync() => await database.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Add_StampsTheSignedInUser()
    {
        var id = await AddNoteAsUserAsync(UserA, "mine");

        await using var dbContext = CreateContext(UserA);
        var note = await dbContext.Notes.SingleAsync(n => n.Id == id, TestContext.Current.CancellationToken);
        note.UserId.ShouldBe(UserA);
    }

    [Fact]
    public async Task Query_ReturnsOnlyTheSignedInUsersRows()
    {
        await AddNoteAsUserAsync(UserA, "a's note");
        await AddNoteAsUserAsync(UserB, "b's note");

        await using var dbContext = CreateContext(UserB);
        var notes = await dbContext.Notes.ToListAsync(TestContext.Current.CancellationToken);

        notes.ShouldHaveSingleItem().Text.ShouldBe("b's note");
    }

    [Fact]
    public async Task Query_ReturnsNothing_WhenSignedOut()
    {
        await AddNoteAsUserAsync(UserA, "a's note");

        await using var dbContext = CreateContext(null);
        var count = await dbContext.Notes.CountAsync(TestContext.Current.CancellationToken);

        count.ShouldBe(0);
    }

    [Fact]
    public async Task Save_Throws_WhenSignedOut()
    {
        await using var dbContext = CreateContext(null);
        dbContext.Notes.Add(new TestNote { Text = "nobody's" });

        await Should.ThrowAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Update_Throws_ForAnotherUsersRow()
    {
        var id = await AddNoteAsUserAsync(UserA, "a's note");

        // Simulates user B trying to edit a row by id, bypassing the query filter.
        await using var dbContext = CreateContext(UserB);
        var stolen = new TestNote { Id = id, UserId = UserA, Text = "changed by b" };
        dbContext.Notes.Update(stolen);

        await Should.ThrowAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Update_Throws_WhenReassigningOwnRowToAnotherUser()
    {
        var id = await AddNoteAsUserAsync(UserA, "a's note");

        await using var dbContext = CreateContext(UserA);
        var note = await dbContext.Notes.SingleAsync(n => n.Id == id, TestContext.Current.CancellationToken);
        note.UserId = UserB;

        await Should.ThrowAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Decimal_IsStoredWithSixDecimalPlaces()
    {
        var id = await AddNoteAsUserAsync(UserA, "precise", amount: 123456789012.123456m);

        await using var dbContext = CreateContext(UserA);
        var note = await dbContext.Notes.SingleAsync(n => n.Id == id, TestContext.Current.CancellationToken);

        note.Amount.ShouldBe(123456789012.123456m);
        dbContext.Model.FindEntityType(typeof(TestNote))!.FindProperty(nameof(TestNote.Amount))!
            .GetColumnType().ShouldBe("decimal(18,6)");
    }

    [Fact]
    public void UserFilter_IsAppliedToUserOwnedEntities()
    {
        using var dbContext = CreateContext(UserA);
        var entityType = dbContext.Model.FindEntityType(typeof(TestNote))!;

        entityType.FindDeclaredQueryFilter(AppDbContext.UserOwnedFilter).ShouldNotBeNull();
    }

    private TestDbContext CreateContext(string? userId) =>
        TestDbContext.Create(database.ConnectionString, new TestUser(userId));

    private async Task<Guid> AddNoteAsUserAsync(string userId, string text, decimal amount = 0m)
    {
        await using var dbContext = CreateContext(userId);
        var note = new TestNote { Text = text, Amount = amount };
        dbContext.Notes.Add(note);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return note.Id;
    }
}
