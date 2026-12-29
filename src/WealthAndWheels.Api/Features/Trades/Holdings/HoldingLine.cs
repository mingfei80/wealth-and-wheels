using System.Text.Json.Serialization;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>
/// One thing that happened to the shares of a holding. When some shares are sold, the sale takes its part of every line, the
/// same way as its part of the cost. The amount is what was paid for a buy, and what was received for the other types.
/// </summary>
public sealed record HoldingLine(HoldingLineType Type, DateOnly Date, Guid SecurityId)
{
    /// <summary>The shares that were bought, sold or paid for, or the shares there are after a split or merger.</summary>
    public decimal? Quantity { get; init; }

    public decimal AmountGbp { get; init; }

    /// <summary>Already included in the amount.</summary>
    public decimal ChargesGbp { get; init; }

    /// <summary>What the broker's file doesn't say. For information only. Null when there is nothing to add.</summary>
    public TradeEstimate? Estimate { get; init; }

    /// <summary>The quantity and the amount before a part was sold. Null when the line was never divided.</summary>
    public decimal? FullQuantity { get; init; }

    public decimal? FullAmountGbp { get; init; }

    /// <summary>In <see cref="PriceCurrency"/>. For display only.</summary>
    public decimal? UnitPrice { get; init; }

    public string? PriceCurrency { get; init; }

    public bool IsIncome => Type is HoldingLineType.Dividend or HoldingLineType.Bonus;

    /// <summary>
    /// What a buy cost in the currency of the shares. In pounds that is the amount that was paid. In another currency it is
    /// shares × price, so without charges, and null when the price isn't known in that currency.
    /// </summary>
    public ShareCost? GetShareCost(string currency)
    {
        if (Type != HoldingLineType.Buy)
        {
            return null;
        }

        if (currency == "GBP")
        {
            return new ShareCost(AmountGbp, false);
        }

        var (price, isEstimated) = PriceCurrency == currency ? (UnitPrice, false)
            : Estimate?.ForeignCurrency == currency ? (Estimate.ForeignPrice, Estimate.IsPriceEstimated)
            : (null, false);
        // In whole cents, so the lines on the screen add up.
        return Quantity * price is { } amount ? new ShareCost(Math.Round(amount, 2), isEstimated) : null;
    }

    public static HoldingLine From(AccountTransaction item, TradeEstimate? estimate = null)
    {
        var type = item.Type switch
        {
            TransactionType.Buy => HoldingLineType.Buy,
            TransactionType.Sell => HoldingLineType.Sell,
            TransactionType.Dividend => HoldingLineType.Dividend,
            TransactionType.Bonus => HoldingLineType.Bonus,
            _ => throw new ArgumentOutOfRangeException(nameof(item), item.Type, "Doesn't belong to a holding."),
        };

        return new HoldingLine(type, item.TradeDate, item.SecurityId!.Value)
        {
            Quantity = item.Quantity,
            AmountGbp = item.Type == TransactionType.Buy ? -item.AmountGbp : item.AmountGbp,
            ChargesGbp = item.FeesGbp,
            Estimate = estimate,
            UnitPrice = item.UnitPrice,
            PriceCurrency = item.PriceCurrency,
        };
    }

    public static HoldingLine From(CompanyEvent item, HoldingLineType type, decimal quantity) =>
        new(type, item.EffectiveDate, item.NewSecurityId ?? item.SecurityId) { Quantity = quantity };

    /// <summary>Divides the line between the shares that are sold and the ones that are left.</summary>
    public (HoldingLine Sold, HoldingLine Left) Divide(decimal soldQuantity, decimal heldQuantity)
    {
        var sold = this with
        {
            Quantity = Quantity is { } quantity ? Math.Round(quantity * soldQuantity / heldQuantity, 10) : null,
            AmountGbp = Math.Round(AmountGbp * soldQuantity / heldQuantity, 6),
            ChargesGbp = Math.Round(ChargesGbp * soldQuantity / heldQuantity, 6),
            Estimate = Estimate is null
                ? null
                : Estimate with { HiddenChargesGbp = Math.Round(Estimate.HiddenChargesGbp * soldQuantity / heldQuantity, 6) },
            FullQuantity = FullQuantity ?? Quantity,
            FullAmountGbp = FullAmountGbp ?? AmountGbp,
        };
        return (sold, sold with
        {
            Quantity = Quantity - sold.Quantity,
            AmountGbp = AmountGbp - sold.AmountGbp,
            ChargesGbp = ChargesGbp - sold.ChargesGbp,
            Estimate = Estimate is null
                ? null
                : Estimate with { HiddenChargesGbp = Estimate.HiddenChargesGbp - sold.Estimate!.HiddenChargesGbp },
        });
    }
}

/// <summary>A cost in the currency of the shares. It is estimated when the broker only gave a price in pounds.</summary>
public sealed record ShareCost(decimal Amount, bool IsEstimated);

[JsonConverter(typeof(JsonStringEnumConverter<HoldingLineType>))]
public enum HoldingLineType
{
    Buy,
    Dividend,
    Bonus,
    Split,
    Merger,
    Sell,
    Buyout,
    WriteOff,
}
