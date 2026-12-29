using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>The last known price of a company or fund. A new price replaces it.</summary>
public sealed class SecurityPrice : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid SecurityId { get; set; }

    /// <summary>In major units (pounds, not pence) of <see cref="Currency"/>.</summary>
    public decimal Price { get; set; }

    public required string Currency { get; set; }

    /// <summary>When the shares had this price. It can be days before <see cref="CheckedAt"/>, for example after a holiday.</summary>
    public DateTimeOffset QuotedAt { get; set; }

    public DateTimeOffset CheckedAt { get; set; }

    public PriceSource Source { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<PriceSource>))]
public enum PriceSource
{
    /// <summary>From the price provider.</summary>
    Live,

    /// <summary>Typed in by the user. A live price never replaces it.</summary>
    TypedIn,
}
