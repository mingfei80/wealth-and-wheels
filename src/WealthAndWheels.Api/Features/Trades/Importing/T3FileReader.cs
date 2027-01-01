using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Reads T3 files (docs/modules/trades.md). An account has two kinds: capital and income.</summary>
public sealed partial class T3FileReader : IBrokerFileReader
{
    private static readonly string[] _columns =
        ["Trade date", "Settle date", "Reference", "Description", "Unit cost (p)", "Quantity", "Value (£)"];

    public string BrokerCode => "T3";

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
        var rows = ReadRows(content);
        var kind = ReadKind(rows);
        var transactions = new List<FileTransaction>();
        var transferDates = new List<DateOnly>();
        var problems = new List<FileProblem>();
        foreach (var row in rows)
        {
            try
            {
                if (IsTransfer(row))
                {
                    transferDates.Add(ReadDate(row.TradeDate));
                }
                else
                {
                    transactions.Add(ReadTransaction(row, kind));
                }
            }
            catch (FormatException exception)
            {
                problems.Add(new FileProblem(row.LineNumber, exception.Message));
            }
        }

        var (start, end) = FileParsing.ReadPeriod(
            PeriodPattern().Match(fileName), transactions.Select(row => row.TradeDate).Concat(transferDates));
        return new BrokerFile(kind, start, end, transactions, problems)
        {
            AccountType = ReadAccountType(rows),
            TransferDates = transferDates,
        };
    }

    /// <summary>The lines above the columns are dropped unread: they contain the client's name and number.</summary>
    private static List<Row> ReadRows(byte[] content)
    {
        var text = Encoding.Latin1.GetString(content);
        var header = HeaderPattern().Match(text);
        if (!header.Success)
        {
            throw NotThisBroker();
        }

        using var csv = CsvReader.Create(Encoding.UTF8.GetBytes(text[header.Index..]), FileParsing.CsvOptions);
        if (_columns.Except(csv.Headers).Any())
        {
            throw NotThisBroker();
        }

        var linesAbove = text.AsSpan(0, header.Index).Count('\n');
        var rows = new List<Row>();
        while (csv.Read())
        {
            var fields = _columns.Select(column => csv.GetText(column) is { } field and not "n/a" ? field : null).ToArray();
            rows.Add(new Row(
                (int)csv.LineNumber + linesAbove, fields[0], fields[1], fields[2] ?? "", fields[3] ?? "", fields[4], fields[5], fields[6]));
        }

        return rows;
    }

    /// <summary>The two kinds have the same header, so only the rows tell them apart. Both can have fees.</summary>
    private static FileKind ReadKind(List<Row> rows)
    {
        var kinds = rows.Where(row => row.Reference != "MANAGE FEE").Select(row => row.Reference switch
        {
            "ST DIV" or "OVR CR" or "UTC CR" or "LOYALTYU" or "LOYALTYC" => FileKind.Income,
            _ when IsTransfer(row) && row.Value is ['-', ..] => FileKind.Income,
            _ => FileKind.Capital,
        }).Distinct().ToList();
        return kinds.Count == 1
            ? kinds[0]
            : throw new ImportFileException(
                "Can't tell if this is a capital or an income file. Export one of them at a time, for a longer period.");
    }

    /// <summary>
    /// Cash that leaves the income account and enters the capital account, so both files have it. Re-investing a dividend
    /// moves cash too: the dividend and the buy have their own rows.
    /// </summary>
    private static bool IsTransfer(Row row) =>
        row.Reference == "Transfer" || row.Description.StartsWith("Income Re-Investment", StringComparison.Ordinal);

    private static AccountType? ReadAccountType(List<Row> rows)
    {
        var fees = rows.Where(row => row.Reference == "MANAGE FEE").Select(row => row.Description).ToList();
        return fees.Exists(fee => fee.Contains("Lifetime ISA", StringComparison.Ordinal)) ? AccountType.LifetimeIsa
            : fees.Exists(fee => fee.Contains("Shares ISA", StringComparison.Ordinal)) ? AccountType.Isa
            : null;
    }

    private static FileTransaction ReadTransaction(Row row, FileKind kind)
    {
        var isTrade = TradeReferencePattern().IsMatch(row.Reference);
        var type = ReadType(row, isTrade);
        var amount = Number(row.Value, "Value (£)", 18, 6) ?? throw new FormatException("The value is missing.");
        var transaction = new FileTransaction(row.LineNumber, type, ReadDate(row.TradeDate), amount)
        {
            SettleDate = ReadDate(row.SettleDate),
            SourceReference = isTrade ? row.Reference : null,

            // Leaves out the description: it changes when a company is renamed.
            RowHash = isTrade ? null : FileParsing.Hash(
                string.Join('|', kind, row.TradeDate, row.SettleDate, row.Reference, row.Quantity, row.Value)),
            Note = type == TransactionType.Fee && amount > 0 ? "Refund" : null,
        };
        if (isTrade)
        {
            return AddTrade(row, transaction);
        }

        // Other descriptions can contain account and card numbers, so they aren't kept.
        var isLoyaltyBonus = type == TransactionType.Bonus && kind == FileKind.Income;
        return isLoyaltyBonus || type is TransactionType.Dividend or TransactionType.CompanyPayment
            ? transaction with
            {
                Security = ReadSecurity(PaymentSuffixPattern().Replace(row.Description, "")),
                Quantity = Number(row.Quantity, "Quantity", 28, 10),
            }
            : transaction;
    }

    /// <summary>Fees aren't listed: they are what is left after price × quantity.</summary>
    private static FileTransaction AddTrade(Row row, FileTransaction transaction)
    {
        var quantity = Number(row.Quantity, "Quantity", 28, 10);
        var pence = Number(row.UnitCost, "Unit cost (p)", 26, 8);
        var suffix = TradeSuffixPattern().Match(row.Description);
        if (quantity is not > 0 || pence is null || !suffix.Success)
        {
            throw new FormatException("The company, quantity or price is missing.");
        }

        var price = PriceConverter.Convert(pence.Value, PriceUnit.Pence);
        var gross = quantity.Value * price.Amount;
        var isBuy = transaction.Type == TransactionType.Buy;
        var fees = Math.Round(isBuy ? -transaction.AmountGbp - gross : gross - transaction.AmountGbp, 2);

        // Dealing charge, plus stamp duty or currency charge. Outside this range, a number or its unit is wrong.
        if (transaction.AmountGbp < 0 != isBuy || fees < -0.01m || fees > 20 + (gross * 0.02m))
        {
            throw new FormatException("The value doesn't match the quantity and price.");
        }

        return transaction with
        {
            Security = ReadSecurity(row.Description[..suffix.Index]),
            Quantity = quantity,
            UnitPrice = price.Amount,
            PriceCurrency = price.Currency,
            FxRateToGbp = 1,
            FeesGbp = Math.Max(fees, 0),
        };
    }

    private static TransactionType ReadType(Row row, bool isTrade) => row.Reference switch
    {
        _ when isTrade => row.Reference[0] == 'B' ? TransactionType.Buy : TransactionType.Sell,
        "MANAGE FEE" or "COMMISSION" => TransactionType.Fee,
        "INTEREST" => TransactionType.Interest,
        "LISA" or "LOYALTYU" or "LOYALTYC" => TransactionType.Bonus,
        "ST DIV" or "OVR CR" or "UTC CR" => TransactionType.Dividend,
        "TKO CR" or "RDP CR" => TransactionType.CompanyPayment,
        "FPD" => TransactionType.Withdrawal,
        _ when row.Description.Contains("Subscription", StringComparison.Ordinal) => TransactionType.Deposit,
        _ => throw new FormatException("This kind of row isn't supported yet."),
    };

    private static FileSecurity ReadSecurity(string name) => name.Trim() is { Length: > 0 and <= 200 } trimmed
        ? new FileSecurity(trimmed, null, null, "GBP")
        : throw new FormatException("The company's name doesn't have the expected length.");

    private static DateOnly ReadDate(string? text) =>
        DateOnly.TryParseExact(text, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new FormatException("The date can't be read.");

    private static decimal? Number(string? text, string column, int precision, int scale) =>
        FileParsing.ParseNumber(FileParsing.RemoveThousands(text), column, precision, scale);

    private static ImportFileException NotThisBroker() => new("This isn't a T3 file: the expected columns are missing.");

    [GeneratedRegex(@"(\d{4}-\d{2}-\d{2})\s+till\s+(\d{4}-\d{2}-\d{2})")]
    private static partial Regex PeriodPattern();

    [GeneratedRegex("^\"?Trade date\"?,", RegexOptions.Multiline)]
    private static partial Regex HeaderPattern();

    [GeneratedRegex(@"^[BS]\d+$")]
    private static partial Regex TradeReferencePattern();

    [GeneratedRegex(@" [\d,.]+ @ +[\d,.]+$")]
    private static partial Regex TradeSuffixPattern();

    [GeneratedRegex(@"( Overseas)? Dividend Payment$|( Eql -)? UT Cash Payment$| \d\d \d\d Gross Loyalty$| Net \w+ Payment$")]
    private static partial Regex PaymentSuffixPattern();

    private sealed record Row(
        int LineNumber, string? TradeDate, string? SettleDate, string Reference, string Description,
        string? UnitCost, string? Quantity, string? Value);
}
