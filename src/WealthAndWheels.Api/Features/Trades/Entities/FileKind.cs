namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>Some brokers export more than one kind of file for an account.</summary>
public enum FileKind
{
    /// <summary>Trades and cash together.</summary>
    Transactions,
}
