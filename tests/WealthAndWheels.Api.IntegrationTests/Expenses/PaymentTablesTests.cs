using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>The tables have no endpoints yet, so these tests use the database context directly.</summary>
[Collection(SqlServerFixture.SharedDatabase)]
public sealed class PaymentTablesTests(SqlServerFixture database) : IAsyncLifetime
{
    private const string UserA = "user-a";
    private const string UserB = "user-b";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await database.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Payment_IsSavedWithoutAFileOrReference_WhenItIsTypedByHand()
    {
        var typed = CreatePayment(await SaveAccountAsync());
        typed.SourceReference = null;
        typed.AmountGbp = -12.34m;
        typed.Type = PaymentType.Moved;
        await SaveAsync(typed);

        await using var dbContext = CreateContext(UserA);
        var saved = await dbContext.Set<Payment>().SingleAsync(CancellationToken);
        saved.PaymentDate.ShouldBe(typed.PaymentDate);
        saved.Description.ShouldBe(typed.Description);
        saved.AmountGbp.ShouldBe(-12.34m);
        saved.Type.ShouldBe(PaymentType.Moved);
    }

    [Fact]
    public async Task Payment_IsRejected_WhenItIsImportedWithoutAReferenceOrHash()
    {
        var saved = await SeedAsync();
        var payment = CreatePayment(saved.SpendingAccountId);
        payment.StatementImportId = saved.StatementImportId;
        payment.SourceReference = null;

        await ShouldBreakAsync("CK_Payments_ImportedHasReferenceOrHash", () => SaveAsync(payment));
    }

    [Fact]
    public async Task Payment_IsRejected_WhenTheAccountAlreadyHasTheReference()
    {
        var saved = await SeedAsync();

        // Another day and amount: the reference alone decides.
        var payment = CreatePayment(saved.SpendingAccountId);
        payment.PaymentDate = saved.PaymentDate.AddDays(1);
        payment.AmountGbp = 99m;

        await ShouldBreakAsync("IX_Payments_SpendingAccountId_SourceReference", () => SaveAsync(payment));
    }

    [Fact]
    public async Task Payment_IsSaved_WhenAnotherAccountHasTheReference()
    {
        var saved = await SeedAsync();

        await SaveAsync(CreatePayment(await SaveAccountAsync("Another card")));

        await using var dbContext = CreateContext(UserA);
        (await dbContext.Set<Payment>().CountAsync(payment => payment.SourceReference == saved.SourceReference, CancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task EqualPayments_AreBothSaved_WhenTheyHaveNoReference()
    {
        var accountId = await SaveAccountAsync();
        for (var i = 0; i < 2; i++)
        {
            var payment = CreatePayment(accountId);
            payment.SourceReference = null;
            payment.RowHash = "MADE-UP-HASH";
            await SaveAsync(payment);
        }

        await using var dbContext = CreateContext(UserA);
        (await dbContext.Set<Payment>().SumAsync(payment => payment.AmountGbp, CancellationToken)).ShouldBe(9m);
    }

    [Fact]
    public async Task Import_IsRejected_WhenItEndsBeforeItStarts()
    {
        var import = CreateImport(await SaveAccountAsync());
        import.PeriodEndDate = import.PeriodStartDate.AddDays(-1);

        await ShouldBreakAsync("CK_StatementImports_PeriodIsInOrder", () => SaveAsync(import));
    }

    [Fact]
    public async Task Account_IsNotDeleted_WhenItHasAPayment()
    {
        await SaveAsync(CreatePayment(await SaveAccountAsync()));

        await ShouldNotBeDeletedAsync<SpendingAccount>("FK_Payments_SpendingAccounts_SpendingAccountId");
    }

    [Fact]
    public async Task Account_IsNotDeleted_WhenItHasAnImport()
    {
        await SaveAsync(CreateImport(await SaveAccountAsync()));

        await ShouldNotBeDeletedAsync<SpendingAccount>("FK_StatementImports_SpendingAccounts_SpendingAccountId");
    }

    [Fact]
    public async Task Import_IsNotDeleted_WhenItHasAPayment()
    {
        await SeedAsync();

        await ShouldNotBeDeletedAsync<StatementImport>("FK_Payments_StatementImports_StatementImportId");
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangePayments()
    {
        await SeedAsync();

        await database.ShouldBeIsolatedAsync<Payment>(UserA, UserB);
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeImports()
    {
        await SeedAsync();

        await database.ShouldBeIsolatedAsync<StatementImport>(UserA, UserB);
    }

    [Fact]
    public async Task Payment_KeepsItsCategory_WhenItIsSpending()
    {
        var payment = await SaveSortedPaymentAsync();

        await using var dbContext = CreateContext(UserA);
        (await dbContext.Set<Payment>().SingleAsync(CancellationToken)).CategoryId.ShouldBe(payment.CategoryId);
    }

    [Theory]
    [InlineData(PaymentType.MoneyIn)]
    [InlineData(PaymentType.Moved)]
    [InlineData(PaymentType.Investment)]
    [InlineData(PaymentType.Betting)]
    public async Task Payment_IsRejected_WhenItHasACategoryButIsNotSpending(PaymentType type) =>
        await ShouldBreakAsync("CK_Payments_OnlySpendingHasCategory", () => SaveSortedPaymentAsync(type));

    [Fact]
    public async Task CategoryAndGroup_AreNotDeleted_WhenTheyAreUsed()
    {
        await SaveSortedPaymentAsync();

        await ShouldNotBeDeletedAsync<Category>("FK_Payments_Categories_CategoryId");
        await ShouldNotBeDeletedAsync<CategoryGroup>("FK_Categories_CategoryGroups_CategoryGroupId");
    }

    [Fact]
    public async Task CategoryOrGroup_IsRejected_WhenTheNameIsInUse()
    {
        await SaveAsync(CreateGroup("Food", "Groceries"));

        await ShouldBreakAsync("IX_CategoryGroups_UserId_Name", () => SaveAsync(CreateGroup("food")));
        await ShouldBreakAsync("IX_Categories_UserId_Name", () => SaveAsync(CreateGroup("Another group", "groceries")));
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeCategoriesAndGroups()
    {
        await SaveAsync(CreateGroup("Food", "Groceries"));

        await database.ShouldBeIsolatedAsync<Category>(UserA, UserB);
        await database.ShouldBeIsolatedAsync<CategoryGroup>(UserA, UserB);
    }

    [Fact]
    public async Task ShopRule_IsRejected_WhenItsTextIsEmptyOrInUse()
    {
        await SaveAsync(new ShopRule { MatchText = "SHOP A" });

        await ShouldBreakAsync("IX_ShopRules_UserId_MatchText", () => SaveAsync(new ShopRule { MatchText = "Shop a" }));
        await ShouldBreakAsync("CK_ShopRules_HasMatchText", () => SaveAsync(new ShopRule { MatchText = " " }));
    }

    [Fact]
    public async Task ShopRule_KeepsItsCategory_AndOnlySpendingHasOne()
    {
        var group = CreateGroup("Food", "Groceries");
        await SaveAsync(group);
        var categoryId = group.Categories.Single().Id;
        await SaveAsync(new ShopRule { MatchText = "SHOP A", CategoryId = categoryId });

        await ShouldNotBeDeletedAsync<Category>("FK_ShopRules_Categories_CategoryId");
        await ShouldBreakAsync(
            "CK_ShopRules_OnlySpendingHasCategory",
            () => SaveAsync(new ShopRule { MatchText = "SHOP B", Type = PaymentType.Moved, CategoryId = categoryId }));
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeShopRules()
    {
        await SaveAsync(new ShopRule { MatchText = "SHOP A" });

        await database.ShouldBeIsolatedAsync<ShopRule>(UserA, UserB);
    }

    private static async Task ShouldBreakAsync(string rule, Func<Task> save)
    {
        var exception = await Should.ThrowAsync<DbUpdateException>(save);
        exception.InnerException!.Message.ShouldContain(rule);
    }

    private async Task ShouldNotBeDeletedAsync<TEntity>(string link) where TEntity : class
    {
        await using var dbContext = CreateContext(UserA);
        dbContext.Remove(await dbContext.Set<TEntity>().SingleAsync(CancellationToken));

        await ShouldBreakAsync(link, () => dbContext.SaveChangesAsync(CancellationToken));
    }

    /// <summary>Saves a made-up account, file and payment for user A.</summary>
    private async Task<Payment> SeedAsync()
    {
        var import = CreateImport(await SaveAccountAsync());
        await SaveAsync(import);

        var payment = CreatePayment(import.SpendingAccountId);
        payment.StatementImportId = import.Id;
        await SaveAsync(payment);
        return payment;
    }

    private async Task<Payment> SaveSortedPaymentAsync(PaymentType type = PaymentType.Spending)
    {
        var group = CreateGroup("Food", "Groceries");
        await SaveAsync(group);

        var payment = CreatePayment(await SaveAccountAsync());
        payment.CategoryId = group.Categories.Single().Id;
        payment.Type = type;
        await SaveAsync(payment);
        return payment;
    }

    private static CategoryGroup CreateGroup(string name, params string[] categories) =>
        new() { Name = name, Categories = [.. categories.Select(category => new Category { Name = category })] };

    private async Task<Guid> SaveAccountAsync(string name = "Made-up card")
    {
        var account = new SpendingAccount { Name = name, FileFormat = StatementFormat.E1 };
        await SaveAsync(account);
        return account.Id;
    }

    private static StatementImport CreateImport(Guid accountId) => new()
    {
        SpendingAccountId = accountId,
        FileHash = "made-up",
        PeriodStartDate = new DateOnly(2025, 1, 1),
        PeriodEndDate = new DateOnly(2025, 1, 31),
    };

    private static Payment CreatePayment(Guid accountId) => new()
    {
        SpendingAccountId = accountId,
        PaymentDate = new DateOnly(2025, 1, 2),
        Description = "EXAMPLE SHOP",
        AmountGbp = 4.50m,
        SourceReference = "REF-1",
    };

    private async Task SaveAsync(object entity)
    {
        await using var dbContext = CreateContext(UserA);
        dbContext.Add(entity);
        await dbContext.SaveChangesAsync(CancellationToken);
    }

    private TestDbContext CreateContext(string userId) => TestDbContext.Create(database.ConnectionString, new TestUser(userId));
}
