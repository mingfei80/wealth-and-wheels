using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Reads E1 files (docs/modules/expenses.md): a credit card. Only its detailed export has references.</summary>
public sealed class E1FileReader : IStatementFileReader
{
    // The other columns have addresses and more details. They are never read.
    private static readonly string[] _columns = ["Date", "Description", "Amount", "Reference", "Category"];

    public StatementFormat Format => StatementFormat.E1;

    public StatementFile Read(string fileName, byte[] content)
    {
        var (payments, problems) = StatementCsv.Read(Format, content, FileParsing.CsvOptions, _columns, ReadPayment);
        var (start, end) = StatementCsv.ReadPeriod(fileName, payments.Select(payment => payment.PaymentDate));
        return new StatementFile(start, end, payments, problems);
    }

    private static FilePayment ReadPayment(CsvReader csv) => new(
        (int)csv.LineNumber, csv.ReadDate("Date"), StatementCsv.ParseDescription(csv.GetText("Description")), csv.ReadAmount("Amount"))
    {
        SourceCategory = csv.GetText("Category"),

        // The file puts single quotes around it.
        SourceReference = csv.GetText("Reference")?.Trim('\'') is { Length: > 0 and <= 100 } reference
            ? reference
            : throw new FormatException("The reference is missing or too long."),
    };
}
