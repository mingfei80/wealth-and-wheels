using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>
/// Reads E4 files (docs/modules/expenses.md): an online wallet. Only rows in GBP that change the balance are payments.
/// </summary>
public sealed class E4FileReader : IStatementFileReader
{
    // The other columns have addresses, emails and phone numbers. They are never read.
    private static readonly string[] _columns =
        ["Date", "Name", "Type", "Currency", "Net", "Transaction ID", "Reference Txn ID", "Balance", "Balance Impact"];

    public StatementFormat Format => StatementFormat.E4;

    public StatementFile Read(string fileName, byte[] content)
    {
        var balances = new BalanceCheck();
        var names = new Dictionary<string, string?>();
        var (payments, problems) = StatementCsv.Read(
            Format, content, FileParsing.CsvOptions, _columns, csv => ReadPayment(csv, balances, names));
        var (start, end) = StatementCsv.ReadPeriod(fileName, payments.Select(payment => payment.PaymentDate));
        return new StatementFile(start, end, payments, problems);
    }

    /// <summary>Null when the row isn't a payment. <paramref name="names"/> has the name on each row so far, by its reference.</summary>
    private static FilePayment? ReadPayment(CsvReader csv, BalanceCheck balances, Dictionary<string, string?> names)
    {
        // For information: the same payment has another row that changes the balance.
        if (csv.GetText("Balance Impact") == "Memo")
        {
            return null;
        }

        var lineNumber = (int)csv.LineNumber;
        var type = csv.GetText("Type");
        var currency = csv.GetText("Currency") ?? throw new FormatException("The currency is missing.");
        var change = ReadAmount("Net");
        balances.Add(lineNumber, change, ReadAmount("Balance"), currency);

        var reference = csv.GetText("Transaction ID") is { Length: <= 100 } id
            ? id
            : throw new FormatException("The reference is missing or too long.");
        var name = names[reference] = csv.GetText("Name");

        // Money on hold always comes back, in a row of its own. A foreign payment has a row that takes the pounds for it.
        if (currency != "GBP" || type is "Account Hold for Open Authorisation" or "Reversal of General Account Hold")
        {
            return null;
        }

        if (type == "General Currency Conversion")
        {
            name = names.GetValueOrDefault(csv.GetText("Reference Txn ID") ?? "");
        }

        // A move from or to the user's bank has no name.
        return new FilePayment(lineNumber, csv.ReadDate("Date"), StatementCsv.ParseDescription(name ?? type), -change)
        {
            SourceCategory = type,
            SourceReference = reference,
        };

        decimal ReadAmount(string column) =>
            StatementCsv.ParseAmount(FileParsing.RemoveThousands(csv.GetText(column)), column)
            ?? throw new FormatException("The amount or the balance is missing.");
    }
}
