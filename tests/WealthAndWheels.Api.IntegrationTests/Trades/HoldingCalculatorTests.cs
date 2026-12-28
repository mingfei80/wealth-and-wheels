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
        var holdings = Holdings(
            [
                Trade(TransactionType.Buy, 1, 3),
                Trade(TransactionType.Buy, 1, 5, account: _otherAccount),
                Trade(TransactionType.Buy, 10, 4),
                Trade(TransactionType.Sell, 20, 30),
            ],
            [Event(CompanyEventType.Split, 10, before: 1, after: 10)]);

        holdings.Select(holding => (holding.AccountId, holding.Quantity)).ShouldBe([(_account, 4), (_otherAccount, 50)], ignoreOrder: true);
    }

    [Fact]
    public void Merger_MovesTheShares_WithoutARoundingError()
    {
        var merger = Event(CompanyEventType.Merger, 5, before: 70, after: 3.1m);
        merger.NewSecurityId = _newCompany;

        var holdings = Holdings(
            [Trade(TransactionType.Buy, 1, 70), Trade(TransactionType.Sell, 6, 0.1m, _newCompany)], [merger]);

        var holding = holdings.ShouldHaveSingleItem();
        (holding.SecurityId, holding.Quantity).ShouldBe((_newCompany, 3));
    }

    [Fact]
    public void WriteOff_ClosesTheHolding() =>
        Holdings([Trade(TransactionType.Buy, 1, 70)], [Event(CompanyEventType.WriteOff, 5)]).ShouldBeEmpty();

    [Theory]
    [InlineData(null, 0)]
    [InlineData(30, 70)]
    public void Buyout_TakesSharesFromThePaidAccountOnly(int? quantity, int expected)
    {
        var payment = Trade(TransactionType.CompanyPayment, 6, null);
        var buyout = Event(CompanyEventType.Buyout, 5);
        (buyout.CashAccountTransactionId, buyout.CashAccountTransaction, buyout.Quantity) = (payment.Id, payment, quantity);

        var holdings = Holdings(
            [Trade(TransactionType.Buy, 1, 100), Trade(TransactionType.Buy, 1, 8, account: _otherAccount), payment], [buyout]);

        holdings.Sum(holding => holding.AccountId == _account ? holding.Quantity : 0).ShouldBe(expected);
        holdings.Single(holding => holding.AccountId == _otherAccount).Quantity.ShouldBe(8);
        holdings.ShouldAllBe(holding => !holding.HasWarning);
    }

    [Fact]
    public void Warns_WhenMoreIsSoldThanHeld_EvenIfLaterBuysCoverIt()
    {
        var holding = Holdings(
            [Trade(TransactionType.Buy, 1, 2), Trade(TransactionType.Sell, 3, 40), Trade(TransactionType.Buy, 9, 38)], [])
            .ShouldHaveSingleItem();

        (holding.Quantity, holding.OversoldDate).ShouldBe((0, new DateOnly(2025, 1, 3)));
    }

    [Fact]
    public void SameDay_BuysCountBeforeSells() =>
        Holdings([Trade(TransactionType.Sell, 1, 5), Trade(TransactionType.Buy, 1, 5)], []).ShouldBeEmpty();

    [Fact]
    public void Warns_AboutTheOldestPaymentWithoutAnEvent()
    {
        var payment = Trade(TransactionType.CompanyPayment, 6, null);

        var holding = Holdings(
            [Trade(TransactionType.Buy, 1, 5), payment, Trade(TransactionType.CompanyPayment, 9, null)], []).ShouldHaveSingleItem();

        holding.OpenPayment.ShouldBe(new OpenPayment(payment.Id, payment.TradeDate, 25));
    }

    [Fact]
    public void Sale_UsesTheAverageCost_AndLaterBuysChangeOnlyWhatIsLeft()
    {
        var result = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 10, amountGbp: -1000),
                Trade(TransactionType.Sell, 5, 4, amountGbp: 500),
                Trade(TransactionType.Buy, 9, 6, amountGbp: -1200),
            ],
            []);

        var sale = result.Sales.ShouldHaveSingleItem();
        (sale.ProceedsGbp, sale.CostGbp, sale.DaysHeld, sale.HasWarning).ShouldBe((500, 400, 4, false));
        var holding = result.Holdings.ShouldHaveSingleItem();
        (holding.Quantity, holding.CostGbp, holding.OpenedDate).ShouldBe((12, 1800, new DateOnly(2025, 1, 1)));
    }

    [Fact]
    public void Sales_AddUpToEverything_WhenItCannotBeDividedEvenly()
    {
        var sales = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 3, amountGbp: -100, feesGbp: 1), Trade(TransactionType.Dividend, 1, null, amountGbp: 10),
                Trade(TransactionType.Sell, 2, 1), Trade(TransactionType.Sell, 3, 1), Trade(TransactionType.Sell, 4, 1),
            ],
            []).Sales;

        (sales.Sum(sale => sale.CostGbp), sales.Sum(sale => sale.IncomeGbp), sales.Sum(sale => sale.ChargesGbp)).ShouldBe((100, 10, 1));
    }

    [Fact]
    public void DaysHeld_StartAgain_AfterEverythingWasSold()
    {
        var sales = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 5), Trade(TransactionType.Sell, 10, 5),
                Trade(TransactionType.Buy, 20, 5), Trade(TransactionType.Sell, 22, 5),
            ],
            []).Sales;

        sales.Select(sale => sale.DaysHeld).ShouldBe([9, 2]);
    }

    [Fact]
    public void Merger_MovesTheCost_AndAWriteOffIsASaleForNothing_InEachAccount()
    {
        var merger = Event(CompanyEventType.Merger, 5, before: 10, after: 1);
        merger.NewSecurityId = _newCompany;
        var writeOff = Event(CompanyEventType.WriteOff, 8);
        writeOff.SecurityId = _newCompany;

        var sales = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 70, amountGbp: -300),
                Trade(TransactionType.Buy, 2, 20, account: _otherAccount, amountGbp: -80),
            ],
            [merger, writeOff]).Sales;

        sales.Select(sale => (sale.AccountId, sale.SecurityId, sale.Quantity, sale.ProceedsGbp, sale.CostGbp, sale.DaysHeld))
            .ShouldBe([(_account, _newCompany, 7, 0, 300, 7), (_otherAccount, _newCompany, 2, 0, 80, 6)], ignoreOrder: true);
    }

    [Fact]
    public void Sale_HasAWarning_WhenMoreIsSoldThanHeld() =>
        HoldingCalculator.Calculate([Trade(TransactionType.Buy, 1, 2), Trade(TransactionType.Sell, 3, 40)], [])
            .Sales.ShouldHaveSingleItem().HasWarning.ShouldBeTrue();

    [Fact]
    public void Merger_KeepsTheWarning_WhenTheCostItMovesCannotBeRight()
    {
        var merger = Event(CompanyEventType.Merger, 5, before: 1, after: 1);
        merger.NewSecurityId = _newCompany;

        var sales = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 2), Trade(TransactionType.Sell, 2, 5), Trade(TransactionType.Buy, 3, 10),
                Trade(TransactionType.Sell, 6, 7, _newCompany),
            ],
            [merger]).Sales;

        sales.Select(sale => sale.HasWarning).ShouldBe([true, true]);
    }

    [Fact]
    public void Sale_TakesItsPartOfTheChargesAndTheIncome_AlsoAfterAMerger()
    {
        var merger = Event(CompanyEventType.Merger, 5, before: 1, after: 2);
        merger.NewSecurityId = _newCompany;

        var result = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 10, amountGbp: -1000, feesGbp: 12),
                Trade(TransactionType.Dividend, 3, 10, amountGbp: 30), Trade(TransactionType.Sell, 3, 4, amountGbp: 500, feesGbp: 3),
                Trade(TransactionType.Bonus, 4, null, amountGbp: 6),
                Trade(TransactionType.Sell, 6, 9, _newCompany, amountGbp: 400, feesGbp: 1),
            ],
            [merger]);

        // First 4 of 10 shares. The other 6 become 12, and 9 of them are sold, so 3 are left.
        result.Sales.Select(sale => (sale.CostGbp, sale.ChargesGbp, sale.IncomeGbp)).ShouldBe([(400, 7.8m, 12), (450, 6.4m, 18)]);
        result.Holdings.Select(holding => (holding.Quantity, holding.CostGbp, holding.IncomeGbp)).ShouldBe([(3, 150, 6)]);
        result.Sales[1].Lines.Select(line => (line.Type, line.Date.Day, line.Quantity, line.FullQuantity, line.AmountGbp, line.FullAmountGbp)).ShouldBe(
        [
            (HoldingLineType.Buy, 1, 4.5m, 10, 450, 1000),
            (HoldingLineType.Dividend, 3, 4.5m, 10, 13.5m, 30),
            (HoldingLineType.Bonus, 4, null, null, 4.5m, 6),
            (HoldingLineType.Merger, 5, 9, 12, 0, 0),
            (HoldingLineType.Sell, 6, 9, null, 400, null),
        ]);
    }

    [Fact]
    public void LateIncome_BelongsToTheLastSale_ButNeverChangesAnEarlierYear()
    {
        const int nextYear = 366;
        var result = HoldingCalculator.Calculate(
            [
                Trade(TransactionType.Buy, 1, 5), Trade(TransactionType.Sell, 2, 2), Trade(TransactionType.Sell, 3, 3),
                Trade(TransactionType.Dividend, nextYear - 1, null, amountGbp: 7), Trade(TransactionType.Dividend, nextYear, null, amountGbp: 8),
                Trade(TransactionType.Dividend, 9, null, _newCompany, amountGbp: 9),
            ],
            []);

        result.Sales.Select(sale => sale.IncomeGbp).ShouldBe([0, 7]);
        result.OtherIncome.Select(income => income.Line.AmountGbp).ShouldBe([9, 8]);
        result.Holdings.ShouldBeEmpty();
    }

    [Fact]
    public void Buyout_IsASaleForThePayment()
    {
        var payment = Trade(TransactionType.CompanyPayment, 6, null, amountGbp: 90);
        var buyout = Event(CompanyEventType.Buyout, 5);
        (buyout.CashAccountTransactionId, buyout.CashAccountTransaction) = (payment.Id, payment);

        var sale = HoldingCalculator.Calculate([Trade(TransactionType.Buy, 1, 100), payment], [buyout]).Sales.ShouldHaveSingleItem();

        (sale.Quantity, sale.ProceedsGbp).ShouldBe((100, 90));
        sale.Lines[^1].ShouldBe(new HoldingLine(HoldingLineType.Buyout, buyout.EffectiveDate, _company) { Quantity = 100, AmountGbp = 90 });
    }

    [Fact]
    public void Split_IsALineWithTheNewNumberOfShares()
    {
        var sale = HoldingCalculator.Calculate(
            [Trade(TransactionType.Buy, 1, 3), Trade(TransactionType.Sell, 9, 60)],
            [Event(CompanyEventType.Split, 5, before: 1, after: 20)]).Sales.ShouldHaveSingleItem();

        sale.Lines.Select(line => (line.Type, line.Quantity))
            .ShouldBe([(HoldingLineType.Buy, 3), (HoldingLineType.Split, 60), (HoldingLineType.Sell, 60)]);
    }

    [Fact]
    public void Buyout_LeavesItsPaymentOpen_WhenNoSharesWereHeldThatDay()
    {
        var payment = Trade(TransactionType.CompanyPayment, 6, null);
        var buyout = Event(CompanyEventType.Buyout, 1);
        (buyout.CashAccountTransactionId, buyout.CashAccountTransaction) = (payment.Id, payment);

        var holding = Holdings([Trade(TransactionType.Buy, 2, 5), payment], [buyout]).ShouldHaveSingleItem();

        (holding.Quantity, holding.OpenPayment?.TransactionId).ShouldBe((5, payment.Id));
    }

    private static List<Holding> Holdings(IReadOnlyList<AccountTransaction> transactions, IReadOnlyList<CompanyEvent> events) =>
        HoldingCalculator.Calculate(transactions, events).Holdings;

    private static AccountTransaction Trade(TransactionType type, int day, decimal? quantity, Guid? company = null, Guid? account = null, decimal? amountGbp = null,
        decimal feesGbp = 0) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = account ?? _account,
        SecurityId = company ?? _company,
        Type = type,
        TradeDate = new DateOnly(2025, 1, 1).AddDays(day - 1),
        Quantity = quantity,
        FeesGbp = feesGbp,
        AmountGbp = amountGbp ?? (type == TransactionType.Buy ? -25 : 25),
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
