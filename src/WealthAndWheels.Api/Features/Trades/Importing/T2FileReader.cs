using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>
/// Reads T2 files (docs/modules/trades.md). An account has two kinds: trades, and cash. The cash file repeats the
/// trades as payments, so only its other rows are read.
/// </summary>
public sealed partial class T2FileReader : IBrokerFileReader
{
    /// <summary>The broker rounds the foreign total and the GBP total separately.</summary>
    private const decimal MaxDifference = 0.02m;

    // The first header really is "TextDate".
    private static readonly string[] _tradeColumns =
    [
        "TextDate", "Activity", "Market", "Direction", "Quantity", "Price", "Currency", "Consideration", "Commission",
        "Charges", "Cost/Proceeds", "Conversion rate", "Settlement date", "Order ID",
    ];

    private static readonly string[] _cashColumns =
        ["TextDate", "Summary", "MarketName", "Reference", "PL Amount", "DateUtc", "CurrencyIsoCode"];

    public string BrokerCode => "T2";

    public bool HidesCurrencyCharge => true;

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
        var kind = !_tradeColumns.Except(csv.Headers).Any() ? FileKind.Trades
            : !_cashColumns.Except(csv.Headers).Any() ? FileKind.Cash
            : throw new ImportFileException("This isn't a T2 trade or transaction history file: the expected columns are missing.");

        var transactions = new List<FileTransaction>();
        var tradeDates = new List<DateOnly>();
        var problems = new List<FileProblem>();
        while (csv.Read())
        {
            var line = (int)csv.LineNumber;
            try
            {
                if (kind == FileKind.Cash && IsTradePayment(csv))
                {
                    tradeDates.Add(ReadDate(csv, "TextDate", "dd/MM/yy"));
                }
                else if (kind == FileKind.Cash)
                {
                    transactions.Add(ReadCash(csv, line));
                }
                else if (IsCompanyEvent(csv))
                {
                    problems.Add(new FileProblem(line, DescribeCompanyEvent(csv)) { IsCompanyEvent = true });
                }
                else
                {
                    var trade = ReadTrade(csv, line);
                    transactions.Add(trade);
                    tradeDates.Add(trade.TradeDate);
                }
            }
            catch (FormatException exception)
            {
                problems.Add(new FileProblem(line, exception.Message));
            }
        }

        var (start, end) = FileParsing.ReadPeriod(
            PeriodPattern().Match(fileName), transactions.Select(row => row.TradeDate).Concat(tradeDates), "dd-MM-yyyy");
        return new BrokerFile(kind, start, end, transactions, problems) { TransferDates = tradeDates };
    }

    /// <summary>A split, merger or write-off is listed as shares that come or go for nothing.</summary>
    private static bool IsCompanyEvent(CsvReader csv) =>
        csv.GetText("Activity") is "CORPORATE ACTION" or "TRANSFER"
        && Number(csv, "Price", 28, 8) == 0 && Number(csv, "Cost/Proceeds", 18, 6) == 0;

    private static string DescribeCompanyEvent(CsvReader csv)
    {
        var quantity = Number(csv, "Quantity", 28, 10) ?? throw new FormatException("The quantity is missing.");
        var change = $"{Math.Abs(quantity).ToString("0.##########", CultureInfo.InvariantCulture)} shares {(quantity < 0 ? "removed" : "added")}";
        return $"{ReadName(csv.GetText("Market"))}: {change} on {ReadDate(csv, "TextDate", "dd-MM-yyyy"):yyyy-MM-dd} " +
            "without a payment, for example in a split or a merger. Not saved: record it on the Company events screen.";
    }

    private static FileTransaction ReadTrade(CsvReader csv, int line)
    {
        // A corporate action with a price is a sale to the company, for example in a takeover.
        if (csv.GetText("Activity") is not ("TRADE" or "CORPORATE ACTION"))
        {
            throw new FormatException("This kind of row isn't supported yet.");
        }

        var isBuy = csv.GetText("Direction") switch
        {
            "BUY" => true,
            "SELL" => false,
            _ => throw new FormatException("The direction isn't BUY or SELL."),
        };
        var signedQuantity = Number(csv, "Quantity", 28, 10) ?? 0;
        var statedPrice = Number(csv, "Price", 26, 8) ?? 0;
        var amount = Number(csv, "Cost/Proceeds", 18, 6) ?? throw new FormatException("The total is missing.");
        if (signedQuantity == 0 || signedQuantity > 0 != isBuy || statedPrice <= 0 || amount == 0 || amount < 0 != isBuy)
        {
            throw new FormatException("The quantity, price or total is missing, or doesn't fit the direction.");
        }

        var price = PriceConverter.Convert(statedPrice, csv.GetText("Currency") switch
        {
            "GBP" => PriceUnit.Pence,
            "USD" => PriceUnit.Cents,
            _ => throw new FormatException("The price isn't in GBP or USD."),
        });
        var rate = Number(csv, "Conversion rate", 28, 10);
        if (price.Currency == "GBP")
        {
            rate = 1;
        }
        else if (rate is not > 0)
        {
            throw new FormatException("The exchange rate is missing.");
        }

        // Fees are negative. The commission is in GBP, but the charges are in the currency of the price.
        // The totals catch a wrong unit, rate or unknown fee.
        var fees = (Number(csv, "Commission", 18, 6) ?? 0) + ((Number(csv, "Charges", 18, 6) ?? 0) * rate.Value);
        var consideration = Number(csv, "Consideration", 18, 6) ?? 0;
        if (Math.Abs(consideration + (signedQuantity * price.Amount)) > MaxDifference
            || Math.Abs((consideration * rate.Value) + fees - amount) > MaxDifference
            || fees > 0)
        {
            throw new FormatException("The total doesn't match the quantity, price, exchange rate and fees.");
        }

        return new FileTransaction(line, isBuy ? TransactionType.Buy : TransactionType.Sell, ReadDate(csv, "TextDate", "dd-MM-yyyy"), amount)
        {
            SettleDate = ReadDate(csv, "Settlement date", "dd-MM-yyyy"),
            Security = new FileSecurity(ReadName(csv.GetText("Market")), null, null, price.Currency),
            Quantity = Math.Abs(signedQuantity),
            UnitPrice = price.Amount,
            PriceCurrency = price.Currency,
            FxRateToGbp = rate,
            FeesGbp = Math.Round(-fees, 2),
            SourceReference = csv.GetText("Order ID") is { Length: <= 100 } reference
                ? reference
                : throw new FormatException("The order ID is missing or too long."),
        };
    }

    /// <summary>The price, stamp duty, commission or US sale fee of a trade. The trade file has them all in one row.</summary>
    private static bool IsTradePayment(CsvReader csv) =>
        csv.GetText("Summary") is "Client Consideration" or "SDRT" or "Share Dealing Commissions"
        || (csv.GetText("Summary") is null && UsSaleFeePattern().IsMatch(csv.GetText("MarketName") ?? ""));

    private static FileTransaction ReadCash(CsvReader csv, int line)
    {
        if (csv.GetText("CurrencyIsoCode") != "GBP")
        {
            throw new FormatException("The amount isn't in GBP.");
        }

        var description = csv.GetText("MarketName") ?? "";
        var type = csv.GetText("Summary") switch
        {
            "Dividend" => TransactionType.Dividend,
            "Cash In" => TransactionType.Deposit,
            null when description.StartsWith("Cash Interest", StringComparison.Ordinal) => TransactionType.Interest,
            _ => throw new FormatException("This kind of row isn't supported yet."),
        };
        var amount = Number(csv, "PL Amount", 18, 6) ?? throw new FormatException("The amount is missing.");

        // Descriptions can contain card numbers, so they aren't kept. References are sometimes used twice.
        var transaction = new FileTransaction(line, type, ReadDate(csv, "TextDate", "dd/MM/yy"), amount)
        {
            RowHash = FileParsing.Hash(string.Join('|', type, csv.GetText("DateUtc"), csv.GetText("Reference"), amount.ToString("0.######", CultureInfo.InvariantCulture))),
        };
        if (type != TransactionType.Dividend)
        {
            return transaction;
        }

        var dividend = DividendPattern().Match(description);
        return dividend.Success
            ? transaction with
            {
                // Only US companies' dividends are converted so far. The user checks the currency of a new company.
                Security = new FileSecurity(
                    ReadName(dividend.Groups["name"].Value), null, null, dividend.Groups["converted"].Success ? "USD" : "GBP"),
                Quantity = FileParsing.ParseNumber(dividend.Groups["quantity"].Value, "MarketName", 28, 10),
            }
            : throw new FormatException("The company of the dividend can't be read.");
    }

    /// <summary>The trading hours aren't part of the name, and change from file to file.</summary>
    private static string ReadName(string? market) =>
        TradingHoursPattern().Replace(market ?? "", "") is { Length: > 0 and <= 200 } name
            ? name
            : throw new FormatException("The company's name doesn't have the expected length.");

    private static DateOnly ReadDate(CsvReader csv, string column, string format) =>
        DateOnly.TryParseExact(csv.GetText(column), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new FormatException("The date can't be read.");

    private static decimal? Number(CsvReader csv, string column, int precision, int scale) =>
        FileParsing.ParseNumber(FileParsing.RemoveThousands(csv.GetText(column)), column, precision, scale);

    [GeneratedRegex(@"\((\d{2}-\d{2}-\d{4})\)-\((\d{2}-\d{2}-\d{4})\)")]
    private static partial Regex PeriodPattern();

    [GeneratedRegex(@" Section \d+ Fee ")]
    private static partial Regex UsSaleFeePattern();

    [GeneratedRegex(@"^(?<name>.+) (DIVIDEND|DISTRIBUTION) (?<quantity>[\d.]+)@[\d.]+(?<converted> converted at .+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex DividendPattern();

    [GeneratedRegex(@" \((24 Hours|All Sessions)\)$")]
    private static partial Regex TradingHoursPattern();
}
