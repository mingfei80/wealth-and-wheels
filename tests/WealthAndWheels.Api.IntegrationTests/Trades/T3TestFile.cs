using System.Text;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Builds made-up T3 files.</summary>
public static class T3TestFile
{
    public const string IsaFee = "02/01/2025,02/01/2025,MANAGE FEE,Stocks & Shares ISA To A/C 01X0000000000,n/a,n/a,-1.50";
    public const string LifetimeIsaFee = "02/01/2025,02/01/2025,MANAGE FEE,Lifetime ISA To A/C 01X0000000000,n/a,n/a,-1.50";
    public const string TransferIn = "10/01/2025,10/01/2025,Transfer,Transfer from Income Account ,n/a,n/a,5.00";
    public const string TransferOut = "10/01/2025,10/01/2025,Transfer,Transfer to Capital Account ,n/a,n/a,-5.00";
    public const string ReinvestmentIn = "10/01/2025,10/01/2025,DRIBAAAAA1,Income Re-Investment Example PLC,n/a,n/a,5.00";
    public const string ReinvestmentOut = "10/01/2025,10/01/2025,DRIBAAAAA1,Income Re-Investment Example PLC,n/a,n/a,-5.00";

    private const string Header =
        "Portfolio Summary\nClient Name:,Someone Made-up\nClient Number:,0000000\nValuation as at,01-07-2025 10:00\n\n" +
        "Trade date,Settle date,Reference,Description,Unit cost (p),Quantity,Value (£)\n";

    public static string Name => "2025-01-01 till 2025-06-30.csv";

    public static byte[] Content(params string[] lines) => Encoding.Latin1.GetBytes($"{Header}{string.Join('\n', lines)}\n");

    public static object Create(params string[] lines) => new { name = Name, content = Content(lines) };

    /// <summary>1,000 shares at 150p, plus £11.95.</summary>
    public static string Buy(string reference, string company) =>
        $"03/01/2025,07/01/2025,{reference},{company} 1000 @  150,150,\"1,000.000000\",\"-1,511.95\"";

    public static string Dividend(string company) =>
        $"08/01/2025,08/01/2025,ST DIV,{company} Dividend Payment,n/a,1000.000000,5.00";
}
