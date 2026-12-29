using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Reads one broker's export files. The broker's code picks the reader.</summary>
public interface IBrokerFileReader
{
    string BrokerCode { get; }

    /// <summary>True when the exchange rate of a foreign trade has a currency charge inside it that the file doesn't list.</summary>
    bool HidesCurrencyCharge => false;

    /// <exception cref="BrokerFileException">The file isn't one of this broker's exports.</exception>
    BrokerFile Read(string fileName, byte[] content);
}

/// <summary>What a file contains. Rows that can't be read become problems: they are never skipped silently.</summary>
public sealed record BrokerFile(
    FileKind Kind,
    DateOnly PeriodStartDate,
    DateOnly PeriodEndDate,
    IReadOnlyList<FileTransaction> Transactions,
    IReadOnlyList<FileProblem> Problems)
{
    /// <summary>The kind of account the file says it is from. Null when it doesn't say.</summary>
    public AccountType? AccountType { get; init; }

    /// <summary>The dates of payments that are also in the account's other kind of file.</summary>
    public IReadOnlyList<DateOnly> TransferDates { get; init; } = [];
}

/// <summary>One row, already in the units the database stores: prices in major units, and a signed amount after fees.</summary>
public sealed record FileTransaction(int LineNumber, TransactionType Type, DateOnly TradeDate, decimal AmountGbp)
{
    public DateOnly? SettleDate { get; init; }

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

public sealed record FileProblem(int LineNumber, string Message)
{
    /// <summary>The row is understood, but it is a company event and not a transaction.</summary>
    public bool IsCompanyEvent { get; init; }
}

/// <summary>The whole file can't be read. The message is shown to the user.</summary>
public sealed class BrokerFileException(string message) : Exception(message);
