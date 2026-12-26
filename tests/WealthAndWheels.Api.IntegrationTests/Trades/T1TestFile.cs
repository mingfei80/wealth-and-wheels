using System.Text;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Builds made-up T1 files.</summary>
public static class T1TestFile
{
    private const string Header =
        "Action,Time (UTC),ISIN,Ticker,Name,Notes,ID,No. of shares,Price / share,Currency (Price / share),Exchange rate," +
        "Total,Currency (Total),Currency conversion fee,Currency (Currency conversion fee)";

    public static object Create(string startDate, string endDate, params string[] lines) => new
    {
        name = $"from_{startDate}_to_{endDate}_x.csv",
        content = Encoding.UTF8.GetBytes($"{Header}\n{string.Join('\n', lines)}\n"),
    };

    public static string Deposit(string date, string reference, decimal amount) =>
        $"Deposit,{date} 10:00:00,,,,,{reference},,,,,{amount},GBP,,";

    /// <summary>10 shares at 12.50 USD: £100 plus a fee of £0.15.</summary>
    public static string Buy(string date, string reference, string isin, string name) =>
        $"Market buy,{date} 10:00:00,{isin},EX,{name},,{reference},10,12.5,USD,1.25,100.15,GBP,0.15,GBP";

    /// <summary>£4, without a reference, as in the real files.</summary>
    public static string Dividend(string date, string isin, string name) =>
        $"Dividend (Dividend),{date} 10:00:00,{isin},EX,{name},,,10,0.5,USD,0.8,4,GBP,,";
}
