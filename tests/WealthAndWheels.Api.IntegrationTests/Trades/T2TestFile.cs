using System.Text;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Builds made-up T2 files.</summary>
public static class T2TestFile
{
    public const string TradesName = "TradeHistory-X-(01-01-2025)-(30-06-2025).csv";
    public const string CashName = "TransactionHistory-X-(01-01-2025)-(30-06-2025).csv";

    public const string Deposit = "02/01/25,Cash In,Card payment ****0000,-,£500.00,DEPO,10000001,-,0,-,£,500.00,false,2025-01-02T09:00:00,2025-01-02T09:00:00,GBP";
    public const string Interest = "03/01/25,,Cash Interest Paid To Client - Dec24,-,£1.25,DEPO,10000002,-,0,-,£,1.25,false,2025-01-03T09:00:00,2025-01-03T09:00:00,GBP";
    public const string TradePayment = "08/01/25,Client Consideration,Example Inc (24 Hours) CONS 10@12.5 V00OD:1~1 Converted at 0.8,-,£-100.00,WITH,10000003,-,0,-,£,-100.00,false,2025-01-08T09:00:00,2025-01-08T09:00:00,GBP";
    public const string SaleFee = "08/01/25,,Example Inc (24 Hours) Section 31 Fee V00OD:1~2 Converted at 0.8,-,£-0.02,WITH,10000004,-,0,-,£,-0.02,false,2025-01-08T09:00:00,2025-01-08T09:00:00,GBP";

    private const string TradesHeader =
        "TextDate,Time,Activity,Market,Direction,Quantity,Price,Currency,Consideration,Commission,Charges,Cost/Proceeds," +
        "Conversion rate,Order type,Venue ID,Settled?,Settlement date,Order ID";

    private const string CashHeader =
        "TextDate,Summary,MarketName,Period,ProfitAndLoss,Transaction type,Reference,Open level,Close level,Size,Currency," +
        "PL Amount,Cash transaction,DateUtc,OpenDateUtc,CurrencyIsoCode";

    public static byte[] TradesContent(params string[] lines) => Content(TradesHeader, lines);

    public static byte[] CashContent(params string[] lines) => Content(CashHeader, lines);

    public static object TradesFile(params string[] lines) => new { name = TradesName, content = TradesContent(lines) };

    public static object CashFile(params string[] lines) => new { name = CashName, content = CashContent(lines) };

    /// <summary>10 shares at 12.50 USD: £100, without fees.</summary>
    public static string Buy(string reference, string company) =>
        $"06-01-2025,15:00:00,TRADE,{company},BUY,10,1250,USD,-125,0,0,-100,0.8,LIMIT,XOFF,Y,08-01-2025,{reference}";

    /// <summary>40 shares for nothing, as one half of a split.</summary>
    public static string FreeShares(string company) =>
        $"06-01-2025,15:00:00,CORPORATE ACTION,{company},BUY,40,0,USD,0,,0,0,0.8,LIMIT,,Y,06-01-2025,Z1-BL1";

    public static string Dividend(string company, string details, string amount) =>
        $"10/01/25,Dividend,{company} DIVIDEND {details},-,£{amount},DEPO,10000005,-,0,-,£,{amount},false,2025-01-10T09:00:00,2025-01-10T09:00:00,GBP";

    // The real files start with a byte order mark.
    private static byte[] Content(string header, string[] lines) =>
        [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes($"{header}\n{string.Join('\n', lines)}\n")];
}
