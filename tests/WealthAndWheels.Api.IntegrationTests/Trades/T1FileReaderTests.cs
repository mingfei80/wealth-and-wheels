using System.Text;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Importing;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Every row is made up.</summary>
public sealed class T1FileReaderTests
{
    private const string FileName = "from_2025-01-01_to_2025-06-30_abc.csv";

    private const string Header =
        "Action,Time (UTC),ISIN,Ticker,Name,Notes,ID,No. of shares,Price / share,Currency (Price / share),Exchange rate," +
        "Total,Currency (Total),Withholding tax,Currency (Withholding tax),Currency conversion fee,Currency (Currency conversion fee)";

    private const string UsdBuy =
        "Market buy,2025-01-02 10:00:00+00:00,US0000000001,EXA,\"Example, Inc\",,R1,10,12.5,USD,1.25,100.15,GBP,,,0.15,GBP";

    private const string Dividend =
        "Dividend (Dividend),2025-02-03 10:00:00+00:00,US0000000001,EXA,\"Example, Inc\",,,10,0.5,USD,0.8,4.00,GBP,0.75,USD,,";

    [Fact]
    public void Read_DividesByTheRate_AndIncludesFees_ForABuy()
    {
        var row = Read(UsdBuy).Transactions.ShouldHaveSingleItem();

        row.ShouldBe(new FileTransaction(2, TransactionType.Buy, new DateOnly(2025, 1, 2), -100.15m)
        {
            Security = new FileSecurity("Example, Inc", "EXA", "US0000000001", "USD"),
            Quantity = 10m,
            UnitPrice = 12.5m,
            PriceCurrency = "USD",
            FxRateToGbp = 0.8m,
            FeesGbp = 0.15m,
            SourceReference = "R1",
        });
    }

    [Fact]
    public void Read_MultipliesByTheRate_AndHashesTheRow_ForADividend()
    {
        var row = Read(Dividend).Transactions.ShouldHaveSingleItem();

        row.AmountGbp.ShouldBe(4m);
        row.FxRateToGbp.ShouldBe(0.8m);
        row.Note.ShouldBe("Tax withheld: 0.75 USD");
        row.SourceReference.ShouldBeNull();
        row.RowHash!.Length.ShouldBe(64);
        row.RowHash.ShouldBe(Read(UsdBuy, Dividend).Transactions[1].RowHash);
    }

    [Theory]
    [InlineData("Limit sell,2025-01-02 10:00:00,GB0000000001,EXB,Example plc,,R2,10,150,GBX,1,14.90,GBP,,,0.10,GBP", TransactionType.Sell, 14.90)]
    [InlineData("Deposit,2025-01-02 10:00:00,,,,Private note,R3,,,,,500,GBP,,,,", TransactionType.Deposit, 500)]
    [InlineData("Withdrawal,2025-01-02 10:00:00,,,,,R4,,,,,-20,GBP,,,,", TransactionType.Withdrawal, -20)]
    [InlineData("Interest on cash,2025-01-02 10:00:00,,,,,R5,,,,,0.12,GBP,,,,", TransactionType.Interest, 0.12)]
    public void Read_SignsTheAmount_AndIgnoresNotes(string line, TransactionType type, double amountGbp)
    {
        var row = Read(line).Transactions.ShouldHaveSingleItem();

        row.Type.ShouldBe(type);
        row.AmountGbp.ShouldBe((decimal)amountGbp);
        row.Note.ShouldBeNull();
        row.UnitPrice.ShouldBe(type == TransactionType.Sell ? 1.5m : null);
    }

    [Theory]
    [InlineData("Card debit,2025-01-02 10:00:00,,,,,R6,,,,,-5,GBP,,,,", "The action \"Card debit\" isn't supported yet.")]
    [InlineData("Deposit,2025-01-02 10:00:00,,,,,R7,,,,,5,EUR,,,,", "\"Total\" isn't in GBP.")]
    [InlineData("Deposit,2025-01-02 10:00:00,,,,,R8,,,,,5.0000001,GBP,,,,", "\"Total\" has too many digits.")]
    [InlineData("Market buy,2025-01-02 10:00:00,US0000000001,EXA,Example,,R9,10,12.5,USD,0.8,100,GBP,,,,",
        "The total doesn't match the quantity, price, exchange rate and fees.")]
    public void Read_ReportsAProblem_AndKeepsTheOtherRows(string line, string message)
    {
        var file = Read(line, UsdBuy);

        file.Problems.ShouldBe([new FileProblem(2, message)]);
        file.Transactions.ShouldHaveSingleItem();
    }

    [Fact]
    public void Read_ReportsAProblem_WhenAnUnknownColumnHasAValue()
    {
        var file = new T1FileReader().Read(FileName, Encoding.UTF8.GetBytes($"{Header},New levy\n{UsdBuy},0.5\n"));

        file.Problems.ShouldHaveSingleItem().Message.ShouldBe("The column \"New levy\" isn't supported yet.");
    }

    [Fact]
    public void Read_TakesThePeriodFromTheName_OrElseFromTheRows()
    {
        var named = Read(UsdBuy, Dividend);
        (named.PeriodStartDate, named.PeriodEndDate).ShouldBe((new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30)));

        var renamed = new T1FileReader().Read("renamed.csv", Encoding.UTF8.GetBytes($"{Header}\n{UsdBuy}\n{Dividend}\n"));
        (renamed.PeriodStartDate, renamed.PeriodEndDate).ShouldBe((new DateOnly(2025, 1, 2), new DateOnly(2025, 2, 3)));
    }

    [Fact]
    public void Read_Throws_WhenItIsAnotherKindOfFile() =>
        Should.Throw<ImportFileException>(() => new T1FileReader().Read(FileName, "Date,Amount\n2025-01-01,5\n"u8.ToArray()));

    [Theory]
    [InlineData("Deposit,2025-01-02 10:00:00,,,,,R1,,,,,5,GBP")]
    [InlineData("Deposit,2025-01-02 10:00:00,,,,\"Unclosed,R1,,,,,5,GBP,,,,")]
    public void Read_Throws_WhenTheFileIsDamaged(string line) => Should.Throw<ImportFileException>(() => Read(line, UsdBuy));

    private static BrokerFile Read(params string[] lines) =>
        new T1FileReader().Read(FileName, Encoding.UTF8.GetBytes($"{Header}\n{string.Join('\n', lines)}\n"));
}
