using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Importing;
using static WealthAndWheels.Api.IntegrationTests.Trades.T2TestFile;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Every row is made up.</summary>
public sealed class T2FileReaderTests
{
    [Fact]
    public void Read_ConvertsCents_AndRemovesTheTradingHours_ForABuy()
    {
        var file = ReadTrades(Buy("V00OD:1~1", "Example Inc (24 Hours)"));

        file.Transactions.ShouldHaveSingleItem().ShouldBe(
            new FileTransaction(2, TransactionType.Buy, new DateOnly(2025, 1, 6), -100m)
            {
                SettleDate = new DateOnly(2025, 1, 8),
                Security = new FileSecurity("Example Inc", null, null, "USD"),
                Quantity = 10m,
                UnitPrice = 12.5m,
                PriceCurrency = "USD",
                FxRateToGbp = 0.8m,
                FeesGbp = 0m,
                SourceReference = "V00OD:1~1",
            });
        (file.Kind, file.PeriodStartDate, file.PeriodEndDate)
            .ShouldBe((FileKind.Trades, new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30)));
        file.TransferDates.ShouldBe([new DateOnly(2025, 1, 6)]);
    }

    [Theory]
    [InlineData("TRADE,Example PLC,BUY,200,150,GBP,-300,-3,-1.5,-304.5,1", TransactionType.Buy, 200, -304.5, 4.5)]
    [InlineData("TRADE,Example PLC,SELL,-200,150,GBP,300,-3,0,297,1", TransactionType.Sell, 200, 297, 3)]
    [InlineData("TRADE,Example Inc,SELL,-10,1000,USD,100,-3,-0.5,76.6,0.8", TransactionType.Sell, 10, 76.6, 3.4)]
    [InlineData("CORPORATE ACTION,Example Inc,SELL,-10,1000,USD,100,,0,80,0.8", TransactionType.Sell, 10, 80, 0)]
    public void Read_AddsCommissionInGbp_AndChargesInThePriceCurrency(string row, TransactionType type, double quantity, double amount, double fees)
    {
        var trade = ReadTrades($"06-01-2025,15:00:00,{row},LIMIT,XLON,Y,08-01-2025,V1").Transactions.ShouldHaveSingleItem();

        (trade.Type, trade.Quantity, trade.AmountGbp, trade.FeesGbp)
            .ShouldBe((type, (decimal)quantity, (decimal)amount, (decimal)fees));
    }

    [Fact]
    public void Read_ReportsACompanyEvent_WhenSharesComeForNothing()
    {
        var file = ReadTrades(FreeShares("Example Inc"));

        file.Transactions.ShouldBeEmpty();
        var problem = file.Problems.ShouldHaveSingleItem();
        problem.IsCompanyEvent.ShouldBeTrue();
        problem.Message.ShouldStartWith("Example Inc: 40 shares added on 2025-01-06");
    }

    [Theory]
    [InlineData("TRADE,Example Inc,BUY,10,12.5,USD,-125,0,0,-100,0.8", "doesn't match")]
    [InlineData("TRADE,Example Inc,BUY,10,1250,USD,-125,0,0,-100,1.25", "doesn't match")]
    [InlineData("TRADE,Example Inc,BUY,10,1250,EUR,-125,0,0,-100,0.8", "isn't in GBP or USD")]
    [InlineData("TRADE,Example Inc,SELL,10,1250,USD,-125,0,0,-100,0.8", "doesn't fit the direction")]
    [InlineData("TRADE,Example Inc,BUY,10,0,USD,0,0,0,0,0.8", "doesn't fit the direction")]
    [InlineData("LENDING,Example Inc,BUY,10,1250,USD,-125,0,0,-100,0.8", "isn't supported yet")]
    public void Read_ReportsAProblem_WhenATradeIsWrongOrUnknown(string row, string message)
    {
        var file = ReadTrades($"06-01-2025,15:00:00,{row},LIMIT,XOFF,Y,08-01-2025,V1", Buy("V2", "Example Inc"));

        file.Transactions.ShouldHaveSingleItem();
        var problem = file.Problems.ShouldHaveSingleItem();
        problem.IsCompanyEvent.ShouldBeFalse();
        problem.Message.ShouldContain(message);
    }

    [Fact]
    public void Read_SkipsThePaymentsOfTrades_InACashFile()
    {
        var file = ReadCash(
            Deposit, Interest, TradePayment, SaleFee,
            Dividend("Example Inc (All Sessions)", "10@0.5 converted at 0.8", "3.40"), Dividend("Example PLC", "200@0.055", "-11.00"));

        file.Kind.ShouldBe(FileKind.Cash);
        file.Problems.ShouldBeEmpty();
        file.TransferDates.ShouldBe([new DateOnly(2025, 1, 8), new DateOnly(2025, 1, 8)]);
        file.Transactions.Select(row => (row.Type, row.AmountGbp, row.Security, row.Quantity)).ShouldBe(
        [
            (TransactionType.Deposit, 500m, null, null),
            (TransactionType.Interest, 1.25m, null, null),
            (TransactionType.Dividend, 3.4m, new FileSecurity("Example Inc", null, null, "USD"), 10m),
            (TransactionType.Dividend, -11m, new FileSecurity("Example PLC", null, null, "GBP"), 200m),
        ]);
        file.Transactions.ShouldAllBe(row => row.RowHash != null && row.SourceReference == null && row.Note == null);
    }

    [Fact]
    public void Read_HashesPaymentsDifferently_WhenTheyShareAReference()
    {
        var file = ReadCash(Interest, Interest.Replace(",1.25,", ",\"1,002.50\",", StringComparison.Ordinal));

        file.Transactions.Select(row => row.AmountGbp).ShouldBe([1.25m, 1002.5m]);
        file.Transactions.Select(row => row.RowHash).Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public void Read_ReportsAProblem_ForAnUnknownPayment() =>
        ReadCash(Deposit.Replace("Cash In", "Something new", StringComparison.Ordinal))
            .Problems.ShouldHaveSingleItem().Message.ShouldContain("isn't supported yet");

    [Fact]
    public void Read_Throws_WhenItIsAnotherFile() =>
        Should.Throw<ImportFileException>(() => new T2FileReader().Read(TradesName, "A,B\n1,2\n"u8.ToArray()));

    private static BrokerFile ReadTrades(params string[] lines) => new T2FileReader().Read(TradesName, TradesContent(lines));

    private static BrokerFile ReadCash(params string[] lines) => new T2FileReader().Read(CashName, CashContent(lines));
}
