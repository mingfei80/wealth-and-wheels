using System.Text.Json.Serialization;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>Some brokers export more than one kind of file for an account.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FileKind>))]
public enum FileKind
{
    /// <summary>Trades and cash together.</summary>
    Transactions,

    /// <summary>Trades, deposits and interest.</summary>
    Capital,

    /// <summary>Dividends and bonuses, before they are moved to the capital account.</summary>
    Income,
}
