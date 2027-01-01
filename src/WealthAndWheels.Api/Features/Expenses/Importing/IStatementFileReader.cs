using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Reads the statement files of one format. The file format of the account picks the reader.</summary>
public interface IStatementFileReader
{
    StatementFormat Format { get; }

    /// <summary>How many days without payments are normal before a file, if the format doesn't state its first day.</summary>
    int QuietDays => 0;

    /// <exception cref="ImportFileException">The file doesn't have this format.</exception>
    StatementFile Read(string fileName, byte[] content);
}

/// <summary>What a file contains. Rows that can't be read become problems: they are never skipped silently.</summary>
public sealed record StatementFile(
    DateOnly PeriodStartDate,
    DateOnly PeriodEndDate,
    IReadOnlyList<FilePayment> Payments,
    IReadOnlyList<StatementProblem> Problems);

/// <summary>One row of a file. The amount is positive when money goes out, as in the database.</summary>
public sealed record FilePayment(int LineNumber, DateOnly PaymentDate, string Description, decimal AmountGbp)
{
    public string? SourceCategory { get; init; }

    public string? SourceReference { get; init; }

    /// <summary>Set when there is no reference. The same payment in another file has the same hash.</summary>
    public string? RowHash { get; init; }
}

public sealed record StatementProblem(int LineNumber, string Message);
