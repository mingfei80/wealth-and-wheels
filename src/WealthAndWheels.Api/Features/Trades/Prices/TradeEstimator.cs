using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Importing;

namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>
/// Works out what a broker's file doesn't say about a foreign trade, with the market rate of that day. For information only:
/// no figure in pounds uses it.
/// </summary>
public sealed class TradeEstimator(AppDbContext dbContext, IEnumerable<IBrokerFileReader> readers)
{
    public async Task<IReadOnlyDictionary<Guid, TradeEstimate>> EstimateAsync(CancellationToken cancellationToken)
    {
        var rates = await dbContext.Set<FxRate>().AsNoTracking()
            .ToDictionaryAsync(rate => (rate.Currency, rate.RateDate), rate => rate.RateToGbp, cancellationToken);
        var estimates = new Dictionary<Guid, TradeEstimate>();
        foreach (var trade in await GetForeignTradesAsync(cancellationToken))
        {
            if (trade.TypedPriceUsd is { } typed)
            {
                estimates.Add(trade.Id, new TradeEstimate { ForeignPrice = typed, ForeignCurrency = "USD" });
            }
            else if (rates.TryGetValue((trade.Currency, trade.TradeDate), out var rate))
            {
                estimates.Add(trade.Id, Estimate(trade, rate));
            }
        }

        return estimates;
    }

    /// <summary>The days and currencies of trades that wait for a market rate.</summary>
    public async Task<List<(string Currency, DateOnly Date)>> GetMissingRatesAsync(CancellationToken cancellationToken)
    {
        var known = await dbContext.Set<FxRate>().AsNoTracking()
            .Select(rate => new { rate.Currency, rate.RateDate }).ToListAsync(cancellationToken);
        return [.. (await GetForeignTradesAsync(cancellationToken))
            .Where(trade => trade.TypedPriceUsd is null)
            .Select(trade => (trade.Currency, trade.TradeDate))
            .Except(known.Select(rate => (rate.Currency, rate.RateDate)))];
    }

    private static TradeEstimate Estimate(ForeignTrade trade, decimal marketRate)
    {
        if (trade.BrokerRate is not { } brokerRate)
        {
            return new TradeEstimate { ForeignPrice = Math.Round(trade.UnitPrice / marketRate, 2), ForeignCurrency = trade.Currency, IsPriceEstimated = true };
        }

        // The market moves during the day, so a single estimate can come out below zero. No broker pays its customer to trade.
        var difference = trade.Quantity * trade.UnitPrice * (trade.IsBuy ? brokerRate - marketRate : marketRate - brokerRate);
        return new TradeEstimate { HiddenChargesGbp = Math.Max(0, Math.Round(difference, 2)) };
    }

    /// <summary>
    /// Trades with a charge hidden in the broker's exchange rate, and trades in foreign shares for which the broker only gives
    /// a price in pounds.
    /// </summary>
    private async Task<List<ForeignTrade>> GetForeignTradesAsync(CancellationToken cancellationToken)
    {
        var hidingBrokers = readers.Where(reader => reader.HidesCurrencyCharge).Select(reader => reader.BrokerCode).ToList();
        return await (
            from item in dbContext.Set<AccountTransaction>()
            join broker in dbContext.Set<Broker>() on item.Account.BrokerId equals broker.Id
            where (item.Type == TransactionType.Buy || item.Type == TransactionType.Sell) && item.UnitPrice != null
            let isHidden = item.PriceCurrency != "GBP" && item.FxRateToGbp != null && hidingBrokers.Contains(broker.Code)
            where isHidden || (item.PriceCurrency == "GBP" && item.Security!.QuoteCurrency != "GBP")
            select new ForeignTrade(
                item.Id, item.Type == TransactionType.Buy, item.TradeDate, item.Quantity!.Value, item.UnitPrice!.Value,
                isHidden ? item.PriceCurrency! : item.Security!.QuoteCurrency, isHidden ? item.FxRateToGbp : null,
                isHidden ? null : item.DisplayPriceUsd))
            .ToListAsync(cancellationToken);
    }

    /// <summary>The broker's rate is only filled in when it hides a charge.</summary>
    private sealed record ForeignTrade(
        Guid Id, bool IsBuy, DateOnly TradeDate, decimal Quantity, decimal UnitPrice, string Currency, decimal? BrokerRate, decimal? TypedPriceUsd);
}

public sealed record TradeEstimate
{
    /// <summary>The currency charge inside the broker's exchange rate.</summary>
    public decimal HiddenChargesGbp { get; init; }

    /// <summary>The price in the share's own currency, when the broker only gives pounds.</summary>
    public decimal? ForeignPrice { get; init; }

    public string? ForeignCurrency { get; init; }

    /// <summary>False when the user typed the price in.</summary>
    public bool IsPriceEstimated { get; init; }
}
