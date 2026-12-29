namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>What one unit of a currency was worth on a day. Public market data, so all users share it.</summary>
public sealed class FxRate
{
    public Guid Id { get; set; }

    public required string Currency { get; set; }

    public DateOnly RateDate { get; set; }

    public decimal RateToGbp { get; set; }
}
