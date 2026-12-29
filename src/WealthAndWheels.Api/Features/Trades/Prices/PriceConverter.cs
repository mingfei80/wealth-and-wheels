using System.Text.Json.Serialization;

namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>
/// The only place that turns pence and cents into pounds and dollars. The caller states the unit;
/// it is never guessed from the size of the number.
/// </summary>
public static class PriceConverter
{
    public static MajorUnitPrice Convert(decimal price, PriceUnit unit) => unit switch
    {
        PriceUnit.Pounds => new(price, "GBP"),
        PriceUnit.Pence => new(price / 100m, "GBP"),
        PriceUnit.Dollars => new(price, "USD"),
        PriceUnit.Cents => new(price / 100m, "USD"),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown price unit."),
    };

    /// <summary>For the currency codes of a price provider, which has its own codes for pence and for cents of some countries.</summary>
    public static MajorUnitPrice Convert(decimal price, string currency) => currency switch
    {
        "GBp" or "GBX" => Convert(price, PriceUnit.Pence),
        "ZAc" => new(price / 100m, "ZAR"),
        "ILA" => new(price / 100m, "ILS"),
        _ => new(price, currency),
    };
}

[JsonConverter(typeof(JsonStringEnumConverter<PriceUnit>))]
public enum PriceUnit
{
    Pounds,
    Pence,
    Dollars,
    Cents,
}

/// <summary>A price in pounds or dollars, never pence or cents.</summary>
public sealed record MajorUnitPrice(decimal Amount, string Currency);
