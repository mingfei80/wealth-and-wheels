using System.Globalization;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Importing;
using static WealthAndWheels.Api.Features.Expenses.Entities.StatementFormat;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Every row is made up.</summary>
public sealed class StatementFileReaderTests
{
    private const string E2Row = "02/01/2025,03/01/2025,,EXAMPLE SHOP,4.5";

    [Fact]
    public void E1_KeepsTheReferenceAndCategory()
    {
        var file = Read(
            E1,
            "02/01/2025,EXAMPLE SHOP    MADE-UP TOWN,12.50,\"1 Made-up Road\nMade-up Town\",'REF-1',Example Category",
            "01/01/2025,EXAMPLE REFUND,-3.00,,'REF-2',");

        file.Problems.ShouldBeEmpty();
        file.Payments.ShouldBe(
        [
            new FilePayment(2, new DateOnly(2025, 1, 2), "EXAMPLE SHOP MADE-UP TOWN", 12.50m)
            {
                SourceCategory = "Example Category",
                SourceReference = "REF-1",
            },
            new FilePayment(4, new DateOnly(2025, 1, 1), "EXAMPLE REFUND", -3m) { SourceReference = "REF-2" },
        ]);
    }

    [Fact]
    public void E2_IgnoresTheType_AndCountsEqualPayments()
    {
        var payments = Read(E2, E2Row, "02/01/2025,03/01/2025,Contactless purchase,EXAMPLE  SHOP,4.50", "02/01/2025,03/01/2025,,EXAMPLE SHOP,-4.50").Payments;

        // The recipe of the hash must never change: saved payments keep theirs.
        var hash = FileParsing.Hash("2025-01-02|EXAMPLE SHOP|4.50");
        payments[0].ShouldBe(new FilePayment(2, new DateOnly(2025, 1, 2), "EXAMPLE SHOP", 4.50m) { RowHash = hash });
        payments[1].ShouldBe(payments[0] with { LineNumber = 3 });
        payments[2].RowHash.ShouldNotBe(hash);
    }

    [Theory]
    [InlineData("EXAMPLE SHOP,DEB,,4.50", "EXAMPLE SHOP", "DEB", 4.50)]
    [InlineData("MADE-UP EMPLOYER,,1000,", "MADE-UP EMPLOYER", null, -1000)]
    [InlineData("SHOP, WITH, COMMAS,DEB,,4.50", "SHOP, WITH, COMMAS", "DEB", 4.50)]
    [InlineData("\"SHOP, IN QUOTES\",DEB,,4.50", "SHOP, IN QUOTES", "DEB", 4.50)]
    public void E3_ReadsBothAmounts_AndCommasInTheDescription(string line, string description, string? type, double amountGbp)
    {
        var payment = Read(E3, $"02/01/2025,{line}").Payments.ShouldHaveSingleItem();

        (payment.Description, payment.SourceCategory, payment.AmountGbp).ShouldBe((description, type, (decimal)amountGbp));
        payment.RowHash.ShouldNotBeNull();
    }

    [Fact]
    public void E4_ReadsWhatChangesTheBalanceInPounds()
    {
        var file = Read(
            E4,
            "02/01/2025,Example Shop,General Authorisation,GBP,-4.50,MEMO,,,0.00,Memo",
            "02/01/2025,Example Shop,Express Checkout Payment,GBP,-4.50,PAID,MEMO,1 Made-up Road,-4.50,Debit",
            "02/01/2025,,Bank deposit to made-up wallet,GBP,4.50,BANK,PAID,,0.00,Credit",
            "03/01/2025,,Account Hold for Open Authorisation,GBP,-9.00,HOLD,,,-9.00,Debit",
            "03/01/2025,,Reversal of General Account Hold,GBP,9.00,HOLD-BACK,HOLD,,0.00,Credit",
            "04/01/2025,Example Refund,Payment Refund,GBP,\"1,000.00\",REFUND,,,\"1,000.00\",Credit");

        file.Problems.ShouldBeEmpty();
        file.Payments.ShouldBe(
        [
            new FilePayment(3, Date("2025-01-02"), "Example Shop", 4.50m)
            {
                SourceCategory = "Express Checkout Payment",
                SourceReference = "PAID",
            },
            new FilePayment(4, Date("2025-01-02"), "Bank deposit to made-up wallet", -4.50m)
            {
                SourceCategory = "Bank deposit to made-up wallet",
                SourceReference = "BANK",
            },
            new FilePayment(7, Date("2025-01-04"), "Example Refund", -1000m)
            {
                SourceCategory = "Payment Refund",
                SourceReference = "REFUND",
            },
        ]);
    }

    [Fact]
    public void E4_ShowsAForeignPaymentInPounds_WithItsName()
    {
        var payment = Read(
            E4,
            "02/01/2025,Foreign Shop,Express Checkout Payment,USD,-5.00,ABROAD,,,-5.00,Debit",
            "02/01/2025,,General Currency Conversion,GBP,-4.10,POUNDS,ABROAD,,20.00,Debit",
            "02/01/2025,,General Currency Conversion,USD,5.00,DOLLARS,ABROAD,,0.00,Credit").Payments.ShouldHaveSingleItem();

        (payment.Description, payment.AmountGbp, payment.SourceReference).ShouldBe(("Foreign Shop", 4.10m, "POUNDS"));
    }

    [Fact]
    public void Read_IsRefused_WhenARowIsMissing()
    {
        Should.Throw<ImportFileException>(() => Read(
            E4,
            "02/01/2025,SHOP,Express Checkout Payment,GBP,-1.00,A,,,9.00,Debit",
            "04/01/2025,SHOP,Express Checkout Payment,GBP,-1.00,C,,,7.00,Debit")).Message.ShouldStartWith("The balance on line 3 ");
        Should.Throw<ImportFileException>(() => Read(
            E5,
            "02 Jan 2025,Payment,SHOP,£1.00,,£9.00",
            "04 Jan 2025,Payment,SHOP,£1.00,,£7.00")).Message.ShouldStartWith("The balance on line 6 ");
    }

    [Fact]
    public void E5_ReadsBothAmounts_AndTheLinesAboveTheColumns()
    {
        var file = Read(
            E5,
            "31 Aug 2025,Direct debit,EXAMPLE  BILL,£4.50,,\"£1,000.00\"",
            "01 Sep 2025,Interest added,,,\"£1,000.00\",\"£2,000.00\"",
            "02 Sept 2025,Contactless Payment,EXAMPLE SHOP,£1.00,,\"£1,999.00\"");

        file.Problems.ShouldBeEmpty();
        file.Payments.Select(payment => (payment.LineNumber, payment.PaymentDate, payment.Description, payment.SourceCategory, payment.AmountGbp)).ShouldBe(
        [
            (5, Date("2025-08-31"), "EXAMPLE BILL", "Direct debit", 4.50m),
            (6, Date("2025-09-01"), "Interest added", "Interest added", -1000m),
            (7, Date("2025-09-02"), "EXAMPLE SHOP", "Contactless Payment", 1m),
        ]);
        file.Payments.ShouldAllBe(payment => payment.RowHash != null && payment.SourceReference == null);
    }

    [Theory]
    [InlineData(E1, "2025-01-02,SHOP,1.00,,'REF',", "The date can't be read.")]
    [InlineData(E1, "02/01/2025, ,1.00,,'REF',", "The description is missing or too long.")]
    [InlineData(E1, "02/01/2025,SHOP,,,'REF',", "The amount is missing.")]
    [InlineData(E1, "02/01/2025,SHOP,\"1,00\",,'REF',", "\"Amount\" isn't a number.")]
    [InlineData(E1, "02/01/2025,SHOP,1.005,,'REF',", "\"Amount\" has too many digits.")]
    [InlineData(E1, "02/01/2025,SHOP,1.00,,'',", "The reference is missing or too long.")]
    [InlineData(E2, "02/01/2025,,,SHOP,1.00", "The date can't be read.")]
    [InlineData(E3, "02/01/2025,SHOP,DEB,,", "The row needs either a credit amount or a debit amount.")]
    [InlineData(E3, "02/01/2025,SHOP,DEB,1.00,1.00", "The row needs either a credit amount or a debit amount.")]
    [InlineData(E3, "02/01/2025,SHOP,DEB,,1.00,", "The row has the wrong number of columns.")]
    [InlineData(E3, "02/01/2025,SHOP", "The row has the wrong number of columns.")]
    [InlineData(E4, "02/01/2025,SHOP,Payment,GBP,,A,,,1.00,Debit", "The amount or the balance is missing.")]
    [InlineData(E4, "02/01/2025,SHOP,Payment,GBP,1.00,,,,1.00,Debit", "The reference is missing or too long.")]
    [InlineData(E4, "02/01/2025,SHOP,Payment,,1.00,A,,,1.00,Debit", "The currency is missing.")]
    [InlineData(E5, "02/01/2025,Payment,SHOP,£1.00,,£2.00", "The date can't be read.")]
    [InlineData(E5, "02 Jan 2025,Payment,SHOP,£1.00,,", "The balance is missing.")]
    [InlineData(E5, "02 Jan 2025,Payment,SHOP,,,£2.00", "The row needs either a credit amount or a debit amount.")]
    public void Read_ReportsAProblem_AndKeepsTheOtherRows(StatementFormat format, string line, string message)
    {
        var good = format switch
        {
            E1 => "02/01/2025,SHOP,1.00,,'GOOD',",
            E2 => E2Row,
            E4 => "02/01/2025,SHOP,Payment,GBP,1.00,GOOD,,,2.00,Credit",
            E5 => "02 Jan 2025,Payment,SHOP,£1.00,,£1.00",
            _ => "02/01/2025,SHOP,DEB,,1.00",
        };

        var file = Read(format, line, good);

        var firstLine = format == E5 ? 5 : 2;
        file.Problems.ShouldBe([new StatementProblem(firstLine, message)]);
        file.Payments.ShouldHaveSingleItem().LineNumber.ShouldBe(firstLine + 1);
    }

    [Theory]
    [InlineData(E3, "2025-01-01 till 2025-01-31.csv", "2025-01-01", "2025-01-31")]
    [InlineData(E3, "renamed.csv", "2025-01-02", "2025-01-05")]
    [InlineData(E2, "0000_10012025.csv", "2025-01-03", "2025-01-10")]
    [InlineData(E2, "renamed.csv", "2025-01-03", "2025-01-06")]
    [InlineData(E2, "2024-12-11 till 2025-01-10.csv", "2024-12-11", "2025-01-10")]
    [InlineData(E2, "2024-12-11 till 2025-01-10 made-up_10012025.csv", "2024-12-11", "2025-01-10")]
    public void Read_FindsTheDatesThatTheFileCovers(StatementFormat format, string fileName, string start, string end)
    {
        string[] lines = format == E2
            ? [E2Row, "05/01/2025,06/01/2025,,EXAMPLE SHOP,1"]
            : ["02/01/2025,SHOP,DEB,,1.00", "05/01/2025,SHOP,DEB,,1.00"];

        var file = ReadFile(format, fileName, lines);

        (file.PeriodStartDate, file.PeriodEndDate).ShouldBe((Date(start), Date(end)));
    }

    [Fact]
    public void E2_CanBeEmpty_WhenItsNameStatesTheDates()
    {
        var file = ReadFile(E2, "2024-12-11 till 2025-01-10.csv", []);

        (file.PeriodStartDate, file.PeriodEndDate, file.Payments.Count).ShouldBe((Date("2024-12-11"), Date("2025-01-10"), 0));
    }

    [Fact]
    public void Read_Throws_WhenItIsAnotherFile_OrDamaged()
    {
        Should.Throw<ImportFileException>(() => new E1FileReader().Read("made-up.csv", "Date,Description,Amount\n"u8.ToArray()))
            .Message.ShouldBe("This isn't an E1 file: it has no column \"Reference\".");
        Should.Throw<ImportFileException>(() => Read(E1, "02/01/2025,SHOP,1.00"));
        Should.Throw<ImportFileException>(() => Read(E2));
    }

    private static DateOnly Date(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);

    private static StatementFile Read(StatementFormat format, params string[] lines) => ReadFile(format, "made-up.csv", lines);

    private static StatementFile ReadFile(StatementFormat format, string fileName, string[] lines)
    {
        IStatementFileReader reader = format switch
        {
            E1 => new E1FileReader(),
            E2 => new E2FileReader(),
            E4 => new E4FileReader(),
            E5 => new E5FileReader(),
            _ => new E3FileReader(),
        };
        reader.Format.ShouldBe(format);
        return reader.Read(fileName, StatementTestFile.GetContent(format, lines));
    }
}
