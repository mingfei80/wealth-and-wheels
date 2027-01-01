using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Importing;
using static WealthAndWheels.Api.IntegrationTests.Trades.T3TestFile;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Every row is made up.</summary>
public sealed class T3FileReaderTests
{
    [Fact]
    public void Read_ConvertsPence_AndWorksOutTheFees_ForABuy()
    {
        var file = Read(Buy("B1", "Example plc Ordinary 25p"), IsaFee);

        file.Transactions[0].ShouldBe(new FileTransaction(7, TransactionType.Buy, new DateOnly(2025, 1, 3), -1511.95m)
        {
            SettleDate = new DateOnly(2025, 1, 7),
            Security = new FileSecurity("Example plc Ordinary 25p", null, null, "GBP"),
            Quantity = 1000m,
            UnitPrice = 1.5m,
            PriceCurrency = "GBP",
            FxRateToGbp = 1m,
            FeesGbp = 11.95m,
            SourceReference = "B1",
        });
        (file.Kind, file.AccountType).ShouldBe((FileKind.Capital, AccountType.Isa));
        (file.PeriodStartDate, file.PeriodEndDate).ShouldBe((new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30)));
    }

    [Theory]
    [InlineData("S1,Example plc 100 @  150,150,100.000000,138.05", TransactionType.Sell, 138.05, "Example plc")]
    [InlineData("INTEREST,Interest From 10/12/2024 TO 09/01/2025,n/a,n/a,1.20", TransactionType.Interest, 1.20, null)]
    [InlineData("LISA,Lifetime ISA Bonus ,n/a,n/a,250.00", TransactionType.Bonus, 250, null)]
    [InlineData("Card Web,TopUp Subscription ,n/a,n/a,\"1,000.00\"", TransactionType.Deposit, 1000, null)]
    [InlineData("123456,Transfer Subscription Made-up,n/a,n/a,20.00", TransactionType.Deposit, 20, null)]
    [InlineData("FPD,Payment to Client Bank A/C:000000/******00,n/a,n/a,-20.00", TransactionType.Withdrawal, -20, null)]
    [InlineData("COMMISSION,Trading Offer Refund,n/a,n/a,11.95", TransactionType.Fee, 11.95, null)]
    [InlineData("TKO CR,Example Inc Net Takeover Payment,n/a,n/a,99.00", TransactionType.CompanyPayment, 99, "Example Inc")]
    [InlineData("ST DIV,Example plc Dividend Payment,n/a,10.000000,5.00", TransactionType.Dividend, 5, "Example plc")]
    [InlineData("OVR CR,Example Inc Overseas Dividend Payment,n/a,10.000000,5.00", TransactionType.Dividend, 5, "Example Inc")]
    [InlineData("UTC CR,Example Fund Eql - UT Cash Payment,n/a,n/a,5.00", TransactionType.Dividend, 5, "Example Fund")]
    [InlineData("LOYALTYU,Example Fund 01 25 Gross Loyalty,n/a,n/a,0.10", TransactionType.Bonus, 0.10, "Example Fund")]
    public void Read_KnowsEachKindOfRow(string line, TransactionType type, double amountGbp, string? company)
    {
        var row = Read($"03/01/2025,03/01/2025,{line}").Transactions.ShouldHaveSingleItem();

        (row.Type, row.AmountGbp, row.Security?.Name).ShouldBe((type, (decimal)amountGbp, company));
        (row.SourceReference is null).ShouldBe(type != TransactionType.Sell);
        (row.RowHash is null).ShouldBe(type == TransactionType.Sell);
        row.Note.ShouldBe(type == TransactionType.Fee ? "Refund" : null);
    }

    [Theory]
    [InlineData(TransferIn, TransferOut)]
    [InlineData(ReinvestmentIn, ReinvestmentOut)]
    public void Read_KeepsTransfersApart_AndHashesTheSameFeeDifferentlyInEachKind(string moneyIn, string moneyOut)
    {
        var capital = Read(moneyIn, IsaFee);
        var income = Read(moneyOut, IsaFee);

        (capital.Kind, income.Kind).ShouldBe((FileKind.Capital, FileKind.Income));
        capital.TransferDates.ShouldBe([new DateOnly(2025, 1, 10)]);
        capital.Transactions.ShouldHaveSingleItem().RowHash.ShouldNotBe(income.Transactions.ShouldHaveSingleItem().RowHash);
    }

    [Theory]
    [InlineData("NEW,Something else,n/a,n/a,5.00", "This kind of row isn't supported yet.")]
    [InlineData("B2,Example plc 100 @  150,150,100.000000,-1.50", "The value doesn't match the quantity and price.")]
    [InlineData("B2,Example plc 100 @  150,150,100.000000,150.00", "The value doesn't match the quantity and price.")]
    [InlineData("INTEREST,Interest,n/a,n/a,\"1,50\"", "\"Value (£)\" isn't a number.")]
    public void Read_ReportsAProblem_AndKeepsTheOtherRows(string line, string message)
    {
        var file = Read($"03/01/2025,03/01/2025,{line}", IsaFee);

        file.Problems.ShouldBe([new FileProblem(7, message)]);
        file.Transactions.ShouldHaveSingleItem();
    }

    [Fact]
    public void Read_Throws_WhenTheKindIsUnclear_OrItIsAnotherFile()
    {
        Should.Throw<ImportFileException>(() => Read(IsaFee));
        Should.Throw<ImportFileException>(() => Read(TransferIn, TransferOut));
        Should.Throw<ImportFileException>(() => new T3FileReader().Read(Name, "Date,Amount\n1,2\n"u8.ToArray()));
        Should.Throw<ImportFileException>(() => Read("03/01/2025,INTEREST"));
    }

    [Theory]
    [InlineData("Example plc Ordinary 25p", "EXAMPLE PLC Ordinary Shares 32 17/19 pence", true)]
    [InlineData("Example Group Inc USD0.01", "Example Inc Cash Assented Line", true)]
    [InlineData("Example.com Inc (US)", "Example", true)]
    [InlineData("Example Fund Class A - Income (GBP)", "Example Fund Class B - Income (GBP)", false)]
    public void CompanyNames_MatchWithoutTheShareDetails(string first, string second, bool isSame) =>
        (CompanyNames.GetKey(first) == CompanyNames.GetKey(second)).ShouldBe(isSame);

    private static BrokerFile Read(params string[] lines) => new T3FileReader().Read(Name, Content(lines));
}
