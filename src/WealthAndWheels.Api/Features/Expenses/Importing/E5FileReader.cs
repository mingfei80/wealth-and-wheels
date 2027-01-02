using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Reads E5 files (docs/modules/expenses.md): a bank account with the balance after each payment.</summary>
public sealed partial class E5FileReader : IStatementFileReader
{
    private static readonly string[] _columns = ["Date", "Transaction type", "Description", "Paid out", "Paid in", "Balance"];

    public StatementFormat Format => StatementFormat.E5;

    public StatementFile Read(string fileName, byte[] content)
    {
        // The lines above the columns have the account number and today's balance. They are dropped unread.
        var text = Encoding.UTF8.GetString(content);
        var header = HeaderPattern().Match(text);
        var linesAbove = text.AsSpan(0, header.Index).Count('\n');

        var balances = new BalanceCheck();
        var (payments, problems) = StatementCsv.Read(
            Format, Encoding.UTF8.GetBytes(text[header.Index..]), FileParsing.CsvOptions, _columns, csv => ReadPayment(csv, linesAbove, balances));
        var (start, end) = StatementCsv.ReadPeriod(fileName, payments.Select(payment => payment.PaymentDate));
        return new StatementFile(
            start, end, payments, [.. problems.Select(problem => problem with { LineNumber = problem.LineNumber + linesAbove })]);
    }

    private static FilePayment ReadPayment(CsvReader csv, int linesAbove, BalanceCheck balances)
    {
        var lineNumber = (int)csv.LineNumber + linesAbove;
        var amount = StatementCsv.GetAmountOut(ReadAmount("Paid in"), ReadAmount("Paid out"));
        balances.Add(lineNumber, -amount, ReadAmount("Balance") ?? throw new FormatException("The balance is missing."));

        var type = csv.GetText("Transaction type");
        return new FilePayment(
            lineNumber, csv.ReadDate("Date", "dd MMM yyyy", "dd MMM't' yyyy"), StatementCsv.ParseDescription(csv.GetText("Description") ?? type), amount)
        {
            SourceCategory = type,
        };

        decimal? ReadAmount(string column) =>
            StatementCsv.ParseAmount(FileParsing.RemoveThousands(csv.GetText(column))?.Replace("£", "", StringComparison.Ordinal), column);
    }

    [GeneratedRegex("^\"?Date\"?,", RegexOptions.Multiline)]
    private static partial Regex HeaderPattern();
}
