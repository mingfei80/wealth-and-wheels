using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Shared by the statement readers. A <see cref="FormatException"/> becomes a problem on that row.</summary>
public static partial class StatementCsv
{
    /// <summary><paramref name="readPayment"/> gives null for a row that isn't a payment.</summary>
    public static (List<FilePayment> Payments, List<StatementProblem> Problems) Read(
        StatementFormat format, byte[] content, CsvReaderOptions options, string[] columns, Func<CsvReader, FilePayment?> readPayment)
    {
        try
        {
            using var csv = CsvReader.Create(content, options);
            if (columns.Except(csv.Headers).FirstOrDefault() is { } missing)
            {
                throw new ImportFileException($"This isn't an {format} file: it has no column \"{missing}\".");
            }

            var payments = new List<FilePayment>();
            var problems = new List<StatementProblem>();
            while (csv.Read())
            {
                try
                {
                    if (readPayment(csv) is { } payment)
                    {
                        payments.Add(payment.SourceReference is null ? payment with { RowHash = Hash(payment) } : payment);
                    }
                }
                catch (FormatException exception)
                {
                    problems.Add(new StatementProblem((int)csv.LineNumber, exception.Message));
                }
            }

            return (payments, problems);
        }
        catch (CsvFormatException)
        {
            throw new ImportFileException("The file is damaged: a row has a missing quote or the wrong number of columns.");
        }
    }

    /// <summary>A file named "2025-01-01 till 2025-12-31.csv" states its dates. Others cover the first to the last date of their rows.</summary>
    public static (DateOnly Start, DateOnly End) ReadPeriod(string fileName, IEnumerable<DateOnly> rowDates) =>
        FileParsing.ReadPeriod(PeriodPattern().Match(fileName), rowDates);

    public static DateOnly ReadDate(this CsvReader csv, string column) => csv.ReadDate(column, "dd/MM/yyyy");

    public static DateOnly ReadDate(this CsvReader csv, string column, params string[] formats) =>
        DateOnly.TryParseExact(csv.GetText(column), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new FormatException("The date can't be read.");

    public static decimal ReadAmount(this CsvReader csv, string column) =>
        ParseAmount(csv.GetText(column), column) ?? throw new FormatException("The amount is missing.");

    /// <summary>Pounds and pence. More decimals mean that the number is something else.</summary>
    public static decimal? ParseAmount(string? text, string column) => FileParsing.ParseNumber(text, column, 14, 2);

    /// <summary>For a bank with one column for money in and one for money out.</summary>
    public static decimal GetAmountOut(decimal? credit, decimal? debit) => (credit, debit) switch
    {
        (null, { } amount) => amount,
        ({ } amount, null) => -amount,
        _ => throw new FormatException("The row needs either a credit amount or a debit amount."),
    };

    /// <summary>The text as printed, with single spaces. It must fit the database column.</summary>
    public static string ParseDescription(string? text) =>
        ExpensesRules.UseSingleSpaces(text) is { Length: > 0 and <= 500 } description
            ? description
            : throw new FormatException("The description is missing or too long.");

    /// <summary>
    /// Only what the banks print the same in every export. Saved payments keep their hash, so changing this would import
    /// them again.
    /// </summary>
    private static string Hash(FilePayment payment) => FileParsing.Hash(string.Create(
        CultureInfo.InvariantCulture, $"{payment.PaymentDate:yyyy-MM-dd}|{payment.Description}|{payment.AmountGbp:0.00}"));

    [GeneratedRegex(@"(\d{4}-\d{2}-\d{2})\s+till\s+(\d{4}-\d{2}-\d{2})")]
    private static partial Regex PeriodPattern();
}
