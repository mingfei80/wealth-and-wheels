using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>What the web app shows of a <see cref="HoldingLine"/>. The full quantity and amount are of all shares, before a part was sold.</summary>
public sealed record HoldingLineResponse(
    HoldingLineType Type,
    DateOnly Date,
    string SecurityName,
    decimal? Quantity,
    decimal? FullQuantity,
    decimal? UnitPrice,
    string? PriceCurrency,
    decimal AmountGbp,
    decimal? FullAmountGbp,
    decimal ChargesGbp,
    TradeEstimate? Estimate)
{
    /// <summary>Only for a buy on the Current screen.</summary>
    public ShareCost? ShareCost { get; init; }

    public static HoldingLineResponse From(HoldingLine line, HoldingNames names) => new(
        line.Type, line.Date, names.Securities[line.SecurityId], line.Quantity, line.FullQuantity, line.UnitPrice, line.PriceCurrency,
        line.AmountGbp, line.FullAmountGbp, line.ChargesGbp, line.Estimate);
}
