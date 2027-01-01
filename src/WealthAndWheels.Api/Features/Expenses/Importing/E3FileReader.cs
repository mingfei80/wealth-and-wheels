using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Reads E3 files (docs/modules/expenses.md): a bank account.</summary>
public sealed class E3FileReader : IStatementFileReader
{
    private static readonly string[] _columns =
        ["Transaction Date", "Transaction Description", "Transaction Type", "Credit Amount", "Debit Amount"];

    // The bank doesn't put quotes around a description with a comma, so such a row has too many fields.
    private static readonly CsvReaderOptions _options =
        FileParsing.CsvOptions with { FieldCountMismatch = CsvFieldCountHandling.Allow };

    public StatementFormat Format => StatementFormat.E3;

    public StatementFile Read(string fileName, byte[] content)
    {
        var (payments, problems) = StatementCsv.Read(Format, content, _options, _columns, ReadPayment);
        var (start, end) = StatementCsv.ReadPeriod(fileName, payments.Select(payment => payment.PaymentDate));
        return new StatementFile(start, end, payments, problems);
    }

    private static FilePayment ReadPayment(CsvReader csv)
    {
        var extraFields = csv.FieldCount - csv.Headers.Count;
        var type = extraFields < 0 ? null : GetField("Transaction Type");

        // After a comma in the description, the type is still a code in capitals. Anything else would mix up the amounts.
        if (extraFields != 0 && type?.All(char.IsAsciiLetterUpper) != true)
        {
            throw new FormatException("The row has the wrong number of columns.");
        }

        var description = Enumerable.Range(csv.GetFieldIndex("Transaction Description"), 1 + extraFields).Select(csv.GetString);
        var credit = StatementCsv.ParseAmount(GetField("Credit Amount"), "Credit Amount");
        var debit = StatementCsv.ParseAmount(GetField("Debit Amount"), "Debit Amount");
        if ((credit is null) == (debit is null))
        {
            throw new FormatException("The row needs either a credit amount or a debit amount.");
        }

        return new FilePayment(
            (int)csv.LineNumber, csv.ReadDate("Transaction Date"), StatementCsv.ParseDescription(string.Join(',', description)), debit ?? -credit!.Value)
        {
            SourceCategory = type,
        };

        string? GetField(string column) =>
            csv.GetString(csv.GetFieldIndex(column) + extraFields).Trim() is { Length: > 0 } text ? text : null;
    }
}
