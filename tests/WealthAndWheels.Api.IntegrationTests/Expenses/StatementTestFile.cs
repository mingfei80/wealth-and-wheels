using System.Text;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Builds made-up statement files with the columns of a real one.</summary>
public static class StatementTestFile
{
    /// <summary>A file as the web app sends it. It was downloaded long after its last day, unless the test says otherwise.</summary>
    public static object CreateFile(StatementFormat format, string name, string[] lines, string modifiedDate = "2026-01-01") =>
        new { name, content = GetContent(format, lines), modifiedDate };

    public static byte[] GetContent(StatementFormat format, params string[] lines)
    {
        var header = format switch
        {
            StatementFormat.E1 => "Date,Description,Amount,Address,Reference,Category",
            StatementFormat.E2 => "Transaction Date,Transaction Cleared Date,Transaction Type,Transaction Description,Transaction Amount",
            StatementFormat.E4 => "Date,Name,Type,Currency,Net,Transaction ID,Reference Txn ID,Address Line 1,Balance,Balance Impact",
            StatementFormat.E5 => "Account Name:,Made-up account\nAccount Balance:,£1.00\n\nDate,Transaction type,Description,Paid out,Paid in,Balance",
            _ => "Transaction Date,Transaction Description,Transaction Type,Credit Amount,Debit Amount",
        };
        return Encoding.UTF8.GetBytes($"{header}\n{string.Join('\n', lines)}\n");
    }
}
