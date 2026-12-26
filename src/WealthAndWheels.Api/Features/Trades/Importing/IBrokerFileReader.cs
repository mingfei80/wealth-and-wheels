using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Reads one broker's export files. The broker's code picks the reader.</summary>
public interface IBrokerFileReader
{
    string BrokerCode { get; }

    /// <exception cref="BrokerFileException">The file isn't one of this broker's exports.</exception>
    BrokerFile Read(string fileName, byte[] content);
}

/// <summary>What a file contains. Rows that can't be read become problems: they are never skipped silently.</summary>
public sealed record BrokerFile(
    FileKind Kind,
    DateOnly PeriodStartDate,
    DateOnly PeriodEndDate,
    IReadOnlyList<FileTransaction> Transactions,
    IReadOnlyList<FileProblem> Problems);

/// <summary>One row, already in the units the database stores: prices in major units, and a signed amount after fees.</summary>
public sealed record FileTransaction(int LineNumber, TransactionType Type, DateOnly TradeDate, decimal AmountGbp)
{
    public FileSecurity? Security { get; init; }

    public decimal? Quantity { get; init; }

    public decimal? UnitPrice { get; init; }

    public string? PriceCurrency { get; init; }

    public decimal? FxRateToGbp { get; init; }

    public decimal FeesGbp { get; init; }

    public string? SourceReference { get; init; }

    /// <summary>Set when there is no reference. The same row in another export has the same hash.</summary>
    public string? RowHash { get; init; }

    public string? Note { get; init; }
}

public sealed record FileSecurity(string Name, string? Ticker, string? Isin, string QuoteCurrency);

public sealed record FileProblem(int LineNumber, string Message);

/// <summary>The whole file can't be read. The message is shown to the user.</summary>
public sealed class BrokerFileException(string message) : Exception(message);
