using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>
/// Reads E2 files (docs/modules/expenses.md): a credit card, with one file for each statement. The type column isn't
/// read, because the bank empties it after some months.
/// </summary>
public sealed partial class E2FileReader : IStatementFileReader
{
    private static readonly string[] _columns =
        ["Transaction Date", "Transaction Cleared Date", "Transaction Description", "Transaction Amount"];

    public StatementFormat Format => StatementFormat.E2;

    public int QuietDays => 7;

    public StatementFile Read(string fileName, byte[] content)
    {
        // A statement lists what cleared in its month, so its dates are those. A payment can clear weeks after it was made.
        var clearedDates = new List<DateOnly>();
        var (payments, problems) = StatementCsv.Read(Format, content, FileParsing.CsvOptions, _columns, csv =>
        {
            var payment = ReadPayment(csv);
            clearedDates.Add(csv.ReadDate("Transaction Cleared Date"));
            return payment;
        });

        // The bank's name ends with the day the statement closed, or the day of the export if it was still open. Without a
        // date in the name, this is the lowest date there is.
        _ = DateOnly.TryParseExact(
            LastDayPattern().Match(fileName).Value, "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var lastDay);

        // After quiet weeks, the first payment is long after the statement began. Then the name can state both days.
        var (start, end) = StatementCsv.ReadPeriod(fileName, clearedDates);
        return new StatementFile(start, end > lastDay ? end : lastDay, payments, problems);
    }

    private static FilePayment ReadPayment(CsvReader csv) => new(
        (int)csv.LineNumber,
        csv.ReadDate("Transaction Date"),
        StatementCsv.ParseDescription(csv.GetText("Transaction Description")),
        csv.ReadAmount("Transaction Amount"));

    [GeneratedRegex(@"(?<=_)\d{8}(?!\d)")]
    private static partial Regex LastDayPattern();
}
