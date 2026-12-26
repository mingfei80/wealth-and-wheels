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
