using System.Text;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Builds made-up statement files with the columns of a real one.</summary>
public static class StatementTestFile
{
    /// <summary>A file as the web app sends it.</summary>
    public static object CreateFile(StatementFormat format, string name, string[] lines) =>
        new { name, content = GetContent(format, lines) };

    public static byte[] GetContent(StatementFormat format, params string[] lines)
    {
        var header = format switch
        {
            StatementFormat.E1 => "Date,Description,Amount,Address,Reference,Category",
            StatementFormat.E2 => "Transaction Date,Transaction Cleared Date,Transaction Type,Transaction Description,Transaction Amount",
            _ => "Transaction Date,Transaction Description,Transaction Type,Credit Amount,Debit Amount",
        };
        return Encoding.UTF8.GetBytes($"{header}\n{string.Join('\n', lines)}\n");
    }
}
