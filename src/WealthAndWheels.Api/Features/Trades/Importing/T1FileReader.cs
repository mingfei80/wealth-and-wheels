using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Reads T1 files (docs/modules/trades.md). Trades and cash are in one file.</summary>
public sealed partial class T1FileReader : IBrokerFileReader
{
    private const decimal MaxDifference = 0.02m;

    private static readonly string[] _requiredColumns = ["Action", "ISIN", "ID", "Total", "Currency (Total)"];

    private static readonly string[] _feeColumns =
    [
        "Currency conversion fee", "French transaction tax", "Stamp duty reserve tax", "Stamp duty", "PTM levy",
        "Transaction fee", "Finra fee",
    ];

    // "Notes" is known but never read: it can contain bank details.
    private static readonly HashSet<string> _knownColumns =
    [
        .. _requiredColumns, .. _feeColumns, "Time", "Time (UTC)", "Ticker", "Name", "Notes", "No. of shares", "Price / share",
        "Exchange rate", "Withholding tax", "Result",
    ];

    public string BrokerCode => "T1";

    public BrokerFile Read(string fileName, byte[] content)
    {
        try
        {
            return ReadFile(fileName, content);
        }
        catch (CsvFormatException)
        {
            throw new ImportFileException("The file is damaged: a row has a missing quote or the wrong number of columns.");
        }
    }

    private static BrokerFile ReadFile(string fileName, byte[] content)
    {
        using var csv = CsvReader.Create(content, FileParsing.CsvOptions);
        if (_requiredColumns.Except(csv.Headers).Any())
        {
            throw new ImportFileException("This isn't a T1 file: the expected columns are missing.");
        }

        var transactions = new List<FileTransaction>();
        var problems = new List<FileProblem>();
        while (csv.Read())
        {
            try
            {
                transactions.Add(ReadRow(csv));
            }
            catch (FormatException exception)
            {
                problems.Add(new FileProblem((int)csv.LineNumber, exception.Message));
            }
        }

        var (start, end) = FileParsing.ReadPeriod(PeriodPattern().Match(fileName), transactions.Select(row => row.TradeDate));
        return new BrokerFile(FileKind.Transactions, start, end, transactions, problems);
    }

    private static FileTransaction ReadRow(CsvReader csv)
    {
        var unknown = csv.Headers.FirstOrDefault(column =>
            !_knownColumns.Contains(column) && !column.StartsWith("Currency (", StringComparison.Ordinal) && Text(csv, column) is not null);
        if (unknown is not null)
        {
            throw new FormatException($"The column \"{unknown}\" isn't supported yet.");
        }

        var type = ReadType(Text(csv, "Action"));
        var time = Text(csv, "Time (UTC)") ?? Text(csv, "Time");
        if (!DateTimeOffset.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var tradedAt))
        {
            throw new FormatException("The time can't be read.");
        }

        var total = Number(csv, "Total", 18, 6) ?? throw new FormatException("The total is missing.");
        RequireGbp(csv, "Total");
        var amount = type switch
        {
            TransactionType.Buy or TransactionType.Withdrawal => -Math.Abs(total),
            TransactionType.Sell => Math.Abs(total),
            _ => total,
        };

        var reference = Text(csv, "ID");
        if (reference?.Length > 100)
        {
            throw new FormatException("The reference is too long.");
        }

        var transaction = new FileTransaction((int)csv.LineNumber, type, DateOnly.FromDateTime(tradedAt.UtcDateTime), amount)
        {
            SourceReference = reference,
            RowHash = reference is null ? HashRow(csv, tradedAt) : null,
        };
        return type is TransactionType.Buy or TransactionType.Sell or TransactionType.Dividend
            ? AddSecurity(csv, transaction)
            : transaction;
    }

    private static FileTransaction AddSecurity(CsvReader csv, FileTransaction transaction)
    {
        var quantity = Number(csv, "No. of shares", 28, 10);
        var statedPrice = Number(csv, "Price / share", 28, 10);
        if (quantity is not > 0 || statedPrice is null || Text(csv, "Name") is not { } name || Text(csv, "ISIN") is not { } isin)
        {
            throw new FormatException("The company, quantity or price is missing.");
        }

        var ticker = Text(csv, "Ticker");
        if (name.Length > 200 || isin.Length != 12 || ticker?.Length > 20)
        {
            throw new FormatException("The company's name, ticker or ISIN doesn't have the expected length.");
        }

        var statedCurrency = Text(csv, "Currency (Price / share)") ?? throw new FormatException("The price has no currency.");
        var (price, currency) = statedCurrency == "GBX"
            ? PriceConverter.Convert(statedPrice.Value, PriceUnit.Pence)
            : new MajorUnitPrice(statedPrice.Value, statedCurrency);

        var isDividend = transaction.Type == TransactionType.Dividend;
        var rateToGbp = currency == "GBP" ? 1m : ReadRateToGbp(csv, isDividend);
        var fees = 0m;
        foreach (var column in _feeColumns.Where(column => Number(csv, column, 18, 6) is not (null or 0)))
        {
            RequireGbp(csv, column);
            fees += Number(csv, column, 18, 6)!.Value;
        }

        // Catches a wrong unit, a rate used the wrong way round, or a fee that isn't known.
        var expected = (quantity.Value * price * rateToGbp) + (transaction.Type == TransactionType.Buy ? fees : -fees);
        if (Math.Abs(expected - Math.Abs(transaction.AmountGbp)) > MaxDifference)
        {
            throw new FormatException("The total doesn't match the quantity, price, exchange rate and fees.");
        }

        return transaction with
        {
            Security = new FileSecurity(name, ticker, isin, currency),
            Quantity = quantity,
            UnitPrice = price,
            PriceCurrency = currency,
            FxRateToGbp = Math.Round(rateToGbp, 10),
            FeesGbp = fees,
            Note = Number(csv, "Withholding tax", 18, 6) is { } tax and not 0
                ? $"Tax withheld: {tax.ToString(CultureInfo.InvariantCulture)} {Text(csv, "Currency (Withholding tax)")}"
                : null,
        };
    }

    /// <summary>Trades state the foreign currency per pound, but dividends state the pounds per foreign currency.</summary>
    private static decimal ReadRateToGbp(CsvReader csv, bool isDividend)
    {
        var rate = Number(csv, "Exchange rate", 28, 10);
        return rate is > 0 ? (isDividend ? rate.Value : 1 / rate.Value) : throw new FormatException("The exchange rate is missing.");
    }

    private static TransactionType ReadType(string? action) => action switch
    {
        "Deposit" => TransactionType.Deposit,
        "Withdrawal" => TransactionType.Withdrawal,
        "Interest on cash" or "Lending interest" => TransactionType.Interest,
        not null when action.EndsWith(" buy", StringComparison.Ordinal) => TransactionType.Buy,
        not null when action.EndsWith(" sell", StringComparison.Ordinal) => TransactionType.Sell,
        not null when action.StartsWith("Dividend", StringComparison.Ordinal) => TransactionType.Dividend,
        _ => throw new FormatException($"The action \"{action}\" isn't supported yet."),
    };

    private static string HashRow(CsvReader csv, DateTimeOffset tradedAt)
    {
        string[] columns = ["Action", "ISIN", "No. of shares", "Price / share", "Currency (Price / share)", "Total"];
        var row = string.Join('|', columns.Select(column => Text(csv, column)).Prepend(tradedAt.UtcDateTime.ToString("O")));
        return FileParsing.Hash(row);
    }

    private static void RequireGbp(CsvReader csv, string column)
    {
        if (Text(csv, $"Currency ({column})") != "GBP")
        {
            throw new FormatException($"\"{column}\" isn't in GBP.");
        }
    }

    private static string? Text(CsvReader csv, string column) => csv.GetText(column);

    private static decimal? Number(CsvReader csv, string column, int precision, int scale) =>
        FileParsing.ParseNumber(csv.GetText(column), column, precision, scale);

    [GeneratedRegex(@"from_(\d{4}-\d{2}-\d{2})_to_(\d{4}-\d{2}-\d{2})")]
    private static partial Regex PeriodPattern();
}
