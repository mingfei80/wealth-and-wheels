using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Needs no database. All companies and numbers are made up.</summary>
public sealed class HoldingCalculatorTests
{
    private static readonly Guid _account = Guid.NewGuid();
    private static readonly Guid _otherAccount = Guid.NewGuid();
    private static readonly Guid _company = Guid.NewGuid();
    private static readonly Guid _newCompany = Guid.NewGuid();

    [Fact]
    public void Split_ChangesOnlyEarlierTrades_InEveryAccount()
    {
        var holdings = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 3),
                Trade(TransactionType.Buy, 1, 5, account: _otherAccount),
                Trade(TransactionType.Buy, 10, 4),
                Trade(TransactionType.Sell, 20, 30),
            ],
            [Event(CompanyEventType.Split, 10, before: 1, after: 10)]);

        holdings.ShouldBe([new Holding(_account, _company, 4), new Holding(_otherAccount, _company, 50)], ignoreOrder: true);
    }

    [Fact]
    public void Merger_MovesTheShares_WithoutARoundingError()
    {
        var merger = Event(CompanyEventType.Merger, 5, before: 70, after: 3.1m);
        merger.NewSecurityId = _newCompany;

        var holdings = HoldingCalculator.Calculate(
            [Trade(TransactionType.Buy, 1, 70), Trade(TransactionType.Sell, 6, 0.1m, _newCompany)], [merger]);

        holdings.ShouldHaveSingleItem().ShouldBe(new Holding(_account, _newCompany, 3));
    }

    [Fact]
    public void WriteOff_ClosesTheHolding() =>
        HoldingCalculator.Calculate([Trade(TransactionType.Buy, 1, 70)], [Event(CompanyEventType.WriteOff, 5)]).ShouldBeEmpty();

    [Theory]
    [InlineData(null, 0)]
    [InlineData(30, 70)]
    public void Buyout_TakesSharesFromThePaidAccountOnly(int? quantity, int expected)
    {
        var payment = Trade(TransactionType.CompanyPayment, 6, null);
        var buyout = Event(CompanyEventType.Buyout, 5);
        (buyout.CashAccountTransactionId, buyout.CashAccountTransaction, buyout.Quantity) = (payment.Id, payment, quantity);

        var holdings = HoldingCalculator.Calculate(
            [Trade(TransactionType.Buy, 1, 100), Trade(TransactionType.Buy, 1, 8, account: _otherAccount), payment], [buyout]);

        holdings.Sum(holding => holding.AccountId == _account ? holding.Quantity : 0).ShouldBe(expected);
        holdings.Single(holding => holding.AccountId == _otherAccount).Quantity.ShouldBe(8);
        holdings.ShouldAllBe(holding => !holding.HasWarning);
    }

    [Fact]
    public void Warns_WhenMoreIsSoldThanHeld_EvenIfLaterBuysCoverIt()
    {
        var holding = HoldingCalculator.Calculate(
            [Trade(TransactionType.Buy, 1, 2), Trade(TransactionType.Sell, 3, 40), Trade(TransactionType.Buy, 9, 38)], [])
            .ShouldHaveSingleItem();

        (holding.Quantity, holding.OversoldDate).ShouldBe((0, new DateOnly(2025, 1, 3)));
    }

    [Fact]
    public void SameDay_BuysCountBeforeSells() =>
        HoldingCalculator.Calculate([Trade(TransactionType.Sell, 1, 5), Trade(TransactionType.Buy, 1, 5)], []).ShouldBeEmpty();

    [Fact]
    public void Warns_AboutTheOldestPaymentWithoutAnEvent()
    {
        var payment = Trade(TransactionType.CompanyPayment, 6, null);

        var holding = HoldingCalculator.Calculate(
            [Trade(TransactionType.Buy, 1, 5), payment, Trade(TransactionType.CompanyPayment, 9, null)], []).ShouldHaveSingleItem();

        holding.OpenPayment.ShouldBe(new OpenPayment(payment.Id, payment.TradeDate, 25));
    }

    private static AccountTransaction Trade(TransactionType type, int day, decimal? quantity, Guid? company = null, Guid? account = null) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = account ?? _account,
        SecurityId = company ?? _company,
        Type = type,
        TradeDate = new DateOnly(2025, 1, day),
        Quantity = quantity,
        AmountGbp = 25,
    };

    private static CompanyEvent Event(CompanyEventType type, int day, decimal? before = null, decimal? after = null) => new()
    {
        SecurityId = _company,
        Type = type,
        EffectiveDate = new DateOnly(2025, 1, day),
        SharesBefore = before,
        SharesAfter = after,
    };
}
