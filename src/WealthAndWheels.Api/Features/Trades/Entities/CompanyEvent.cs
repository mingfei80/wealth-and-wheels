using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>Changes the number of shares without a trade. The transactions are never edited: events are applied when holdings are calculated.</summary>
public sealed class CompanyEvent : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid SecurityId { get; set; }

    public Security Security { get; set; } = null!;

    public CompanyEventType Type { get; set; }

    /// <summary>The event counts before the trades of this day.</summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>With <see cref="SharesAfter"/>: 1 and 20 for a 20-for-1 split. For splits and mergers.</summary>
    public decimal? SharesBefore { get; set; }

    public decimal? SharesAfter { get; set; }

    /// <summary>The company whose shares replace the old ones. For mergers.</summary>
    public Guid? NewSecurityId { get; set; }

    public Security? NewSecurity { get; set; }

    /// <summary>The payment for the shares, which also says which account. For buyouts.</summary>
    public Guid? CashAccountTransactionId { get; set; }

    public AccountTransaction? CashAccountTransaction { get; set; }

    /// <summary>The shares the company took back. Null means all of them. For buyouts.</summary>
    public decimal? Quantity { get; set; }

    public string? Note { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<CompanyEventType>))]
public enum CompanyEventType
{
    Split,

    /// <summary>The shares become shares of another company.</summary>
    Merger,

    /// <summary>The company pays cash for some or all shares: a takeover or a tender offer.</summary>
    Buyout,

    /// <summary>The shares are worth nothing.</summary>
    WriteOff,
}
