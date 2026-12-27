using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Shared by the file readers. A <see cref="FormatException"/> becomes a problem on that row.</summary>
public static partial class FileParsing
{
    // A damaged file is refused: guessing could change an amount.
    public static readonly CsvReaderOptions CsvOptions = new()
    {
        Separator = ',',
        TrackLineNumbers = true,
        MalformedData = CsvMalformedDataHandling.Throw,
        FieldCountMismatch = CsvFieldCountHandling.Throw,
    };

    public static string? GetText(this CsvReader csv, string column) =>
        csv.TryGetFieldIndex(column, out var index) && csv.GetString(index).Trim() is { Length: > 0 } text ? text : null;

    /// <summary>"1,000.50" becomes "1000.50". Other commas stay, so the number is refused.</summary>
    public static string? RemoveThousands(string? text) => text is null ? null : ThousandsPattern().Replace(text, "");

    /// <summary>A number that doesn't fit the database column is refused, never rounded.</summary>
    public static decimal? ParseNumber(string? text, string column, int precision, int scale)
    {
        if (text is null)
        {
            return null;
        }

        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"\"{column}\" isn't a number.");
        }

        return decimal.Round(value, scale) == value && Math.Abs(value) < (decimal)Math.Pow(10, precision - scale)
            ? value
            : throw new FormatException($"\"{column}\" has too many digits.");
    }

    public static string Hash(string row) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(row)));

    /// <summary>The file name states the period. A renamed file falls back to its first and last row.</summary>
    public static (DateOnly Start, DateOnly End) ReadPeriod(
        Match fileName, IEnumerable<DateOnly> tradeDates, string dateFormat = "yyyy-MM-dd")
    {
        if (fileName.Success
            && DateOnly.TryParseExact(fileName.Groups[1].Value, dateFormat, out var start)
            && DateOnly.TryParseExact(fileName.Groups[2].Value, dateFormat, out var end)
            && start <= end)
        {
            return (start, end);
        }

        var dates = tradeDates.ToList();
        return dates.Count > 0
            ? (dates.Min(), dates.Max())
            : throw new BrokerFileException("The file has no rows that can be read, and its name doesn't state the dates.");
    }

    [GeneratedRegex(@",(?=\d{3}(\D|$))")]
    private static partial Regex ThousandsPattern();
}
