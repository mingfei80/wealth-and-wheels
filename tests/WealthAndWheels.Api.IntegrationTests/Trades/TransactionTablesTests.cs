using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>The tables have no endpoints yet, so these tests use the database context directly.</summary>
[Collection(SqlServerFixture.SharedDatabase)]
public sealed class TransactionTablesTests(SqlServerFixture database) : IAsyncLifetime
{
    private const string UserA = "user-a";
    private const string UserB = "user-b";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await database.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Transaction_KeepsTenDecimalPlaces()
    {
        var saved = await SeedAsync(transaction =>
        {
            transaction.Quantity = 1234567.0123456789m;
            transaction.UnitPrice = 0.0000000001m;
            transaction.DisplayPriceUsd = 1.0123456789m;
            transaction.FxRateToGbp = 0.7912345678m;
        });

        await using var dbContext = CreateContext(UserA);
        var transaction = await dbContext.Set<AccountTransaction>().SingleAsync(row => row.Id == saved.Id, CancellationToken);

        transaction.Quantity.ShouldBe(1234567.0123456789m);
        transaction.UnitPrice.ShouldBe(0.0000000001m);
        transaction.DisplayPriceUsd.ShouldBe(1.0123456789m);
        transaction.FxRateToGbp.ShouldBe(0.7912345678m);
    }

    [Fact]
    public async Task Transaction_IsSavedWithoutASecurity_WhenItIsCash()
    {
        var saved = await SeedAsync(transaction =>
        {
            transaction.Type = TransactionType.Deposit;
            transaction.SecurityId = null;
            transaction.Quantity = null;
            transaction.UnitPrice = null;
            transaction.PriceCurrency = null;
        });

        saved.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task Transaction_IsRejected_WhenATradeHasNoSecurity() =>
        await ShouldBreakAsync("TradeHasSecurityAndQuantity", transaction => transaction.SecurityId = null);

    [Fact]
    public async Task Transaction_IsRejected_WhenATradeHasNoQuantity() =>
        await ShouldBreakAsync("TradeHasSecurityAndQuantity", transaction => transaction.Quantity = null);

    [Fact]
    public async Task Transaction_IsRejected_WhenTheQuantityIsNegative() =>
        await ShouldBreakAsync("QuantityIsPositive", transaction => transaction.Quantity = -1m);

    [Fact]
    public async Task Transaction_IsRejected_WhenFeesAreNegative() =>
        await ShouldBreakAsync("FeesAreNotNegative", transaction => transaction.FeesGbp = -1m);

    [Fact]
    public async Task Transaction_IsRejected_WhenThePriceHasNoCurrency() =>
        await ShouldBreakAsync("PriceHasCurrency", transaction => transaction.PriceCurrency = null);

    [Fact]
    public async Task Alias_IsRejected_WhenTheBrokerAlreadyUsesTheName()
    {
        await SeedAsync();

        await using var dbContext = CreateContext(UserA);
        var alias = await dbContext.Set<SecurityAlias>().AsNoTracking().SingleAsync(CancellationToken);
        dbContext.Add(new SecurityAlias { SecurityId = alias.SecurityId, BrokerId = alias.BrokerId, Name = alias.Name });

        await Should.ThrowAsync<DbUpdateException>(() => dbContext.SaveChangesAsync(CancellationToken));
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeSecurities() =>
        await ShouldBeIsolatedAsync<Security>();

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeAliases() =>
        await ShouldBeIsolatedAsync<SecurityAlias>();

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeTransactions() =>
        await ShouldBeIsolatedAsync<AccountTransaction>();

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeImportBatches() =>
        await ShouldBeIsolatedAsync<ImportBatch>();

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeCompanyEvents() =>
        await ShouldBeIsolatedAsync<CompanyEvent>();

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeApprovedSales() =>
        await ShouldBeIsolatedAsync<ApprovedSale>();

    [Fact]
    public async Task AnotherUser_CannotReadOrChangeYearLocks() =>
        await ShouldBeIsolatedAsync<YearLock>();

    [Fact]
    public async Task CompanyEvent_IsRejected_WhenASplitHasNoShares()
    {
        var saved = await SeedAsync();
        await using var dbContext = CreateContext(UserA);
        dbContext.Add(new CompanyEvent { SecurityId = saved.SecurityId!.Value, Type = CompanyEventType.Split, SharesBefore = 1m });

        var exception = await Should.ThrowAsync<DbUpdateException>(() => dbContext.SaveChangesAsync(CancellationToken));
        exception.InnerException!.Message.ShouldContain("CK_CompanyEvents_SplitOrMergerHasShares");
    }

    private async Task ShouldBeIsolatedAsync<TEntity>() where TEntity : class, IUserOwned
    {
        await SeedAsync();
        await using var owner = CreateContext(UserA);
        var row = await owner.Set<TEntity>().AsNoTracking().SingleAsync(CancellationToken);

        await using var other = CreateContext(UserB);
        (await other.Set<TEntity>().AnyAsync(CancellationToken)).ShouldBeFalse();

        // Simulates user B changing or deleting a row by its id, without reading it first.
        other.Update(row);
        await Should.ThrowAsync<InvalidOperationException>(() => other.SaveChangesAsync(CancellationToken));
        other.Entry(row).State = EntityState.Deleted;
        await Should.ThrowAsync<InvalidOperationException>(() => other.SaveChangesAsync(CancellationToken));
    }

    private async Task ShouldBreakAsync(string rule, Action<AccountTransaction> change)
    {
        var exception = await Should.ThrowAsync<DbUpdateException>(() => SeedAsync(change));
        exception.InnerException!.Message.ShouldContain($"CK_AccountTransactions_{rule}");
    }

    /// <summary>Saves a made-up broker, account, security, alias, event, approval, year lock and buy for user A.</summary>
    private async Task<AccountTransaction> SeedAsync(Action<AccountTransaction>? change = null)
    {
        await using var dbContext = CreateContext(UserA);
        var broker = new Broker { Code = "T1", Name = "Made-up broker" };
        var security = new Security { Name = "Example plc", QuoteCurrency = "GBP" };
        dbContext.AddRange(broker, security);

        var account = new Account { BrokerId = broker.Id, Code = "A1", Name = "Made-up account" };
        dbContext.Add(account);
        dbContext.Add(new SecurityAlias { SecurityId = security.Id, BrokerId = broker.Id, Name = "EXAMPLE PLC ORD" });

        var writeOff = new CompanyEvent
        {
            SecurityId = security.Id,
            Type = CompanyEventType.WriteOff,
            EffectiveDate = new DateOnly(2025, 2, 1),
        };
        dbContext.Add(writeOff);
        dbContext.Add(new ApprovedSale { AccountId = account.Id, CompanyEventId = writeOff.Id, SaleDate = writeOff.EffectiveDate });
        dbContext.Add(new YearLock { Year = 2025 });

        var batch = new ImportBatch
        {
            AccountId = account.Id,
            FileHash = "made-up",
            PeriodStartDate = new DateOnly(2025, 1, 1),
            PeriodEndDate = new DateOnly(2025, 1, 31),
        };
        dbContext.Add(batch);

        var transaction = new AccountTransaction
        {
            AccountId = account.Id,
            SecurityId = security.Id,
            ImportBatchId = batch.Id,
            Type = TransactionType.Buy,
            TradeDate = new DateOnly(2025, 1, 2),
            Quantity = 10m,
            UnitPrice = 1.5m,
            PriceCurrency = "GBP",
            FeesGbp = 1m,
            AmountGbp = -16m,
        };
        change?.Invoke(transaction);
        dbContext.Add(transaction);
        await dbContext.SaveChangesAsync(CancellationToken);
        return transaction;
    }

    private TestDbContext CreateContext(string userId) => TestDbContext.Create(database.ConnectionString, new TestUser(userId));
}
