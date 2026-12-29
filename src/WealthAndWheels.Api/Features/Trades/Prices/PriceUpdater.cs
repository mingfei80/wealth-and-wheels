using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>Saves the last known prices, and the exchange rates they need.</summary>
public sealed class PriceUpdater(AppDbContext dbContext, HoldingReader holdingReader, TradeEstimator estimator, IPriceProvider provider)
{
    private static readonly TimeSpan _maxAge = TimeSpan.FromMinutes(15);

    // One update at a time, so two open pages never add the same row. The API runs as a single process.
    private static readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Asks for a new price of everything that is held, unless the saved one was checked in the last 15 minutes.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var held = (await holdingReader.CalculateAsync(cancellationToken)).Holdings
                .Where(item => item.Quantity > 0).Select(item => item.SecurityId).ToHashSet();
            var saved = await GetSavedAsync(cancellationToken);
            var oldest = DateTimeOffset.UtcNow - _maxAge;
            var due = (await dbContext.Set<Security>().Where(item => item.Ticker != null).ToListAsync(cancellationToken))
                .Where(item => held.Contains(item.Id)
                    && (!saved.TryGetValue(item.Id, out var price) || (price.Source == PriceSource.Live && price.CheckedAt < oldest)))
                .ToList();

            var quotes = await provider.GetQuotesAsync([.. due.Select(item => item.Ticker!)], cancellationToken);
            foreach (var security in due)
            {
                // An imported ticker can be another company's at the provider. The currency gives that away.
                if (quotes.TryGetValue(security.Ticker!, out var quote) && quote.Currency == security.QuoteCurrency)
                {
                    Save(saved, security.Id, quote.Price, quote.Currency, quote.QuotedAt, PriceSource.Live);
                }
            }

            await UpdateRatesAsync(saved.Values, isNeeded: due.Count > 0, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await AddPastRatesAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Saves the user's choices. Returns the companies whose ticker the provider doesn't know, or null when a company isn't found.
    /// The next refresh gets the exchange rates, so a typed-in price can be saved when the provider doesn't answer.
    /// </summary>
    public async Task<List<Guid>?> SaveAsync(IReadOnlyList<PriceChoice> choices, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var ids = choices.Select(item => item.SecurityId).ToList();
            var securities = await dbContext.Set<Security>()
                .Where(item => ids.Contains(item.Id)).ToDictionaryAsync(item => item.Id, cancellationToken);
            if (securities.Count < ids.Count)
            {
                return null;
            }

            var saved = await GetSavedAsync(cancellationToken);
            var quotes = await provider.GetQuotesAsync([.. choices.Select(item => item.Ticker).OfType<string>()], cancellationToken);
            var unknown = new List<Guid>();
            foreach (var choice in choices)
            {
                if (choice.Ticker is null)
                {
                    Save(saved, choice.SecurityId, choice.Price!.Value, choice.Currency!, DateTimeOffset.UtcNow, PriceSource.TypedIn);
                }
                else if (quotes.TryGetValue(choice.Ticker, out var quote))
                {
                    var security = securities[choice.SecurityId];
                    (security.Ticker, security.QuoteCurrency) = (quote.Ticker, quote.Currency);
                    Save(saved, security.Id, quote.Price, quote.Currency, quote.QuotedAt, PriceSource.Live);
                }
                else
                {
                    unknown.Add(choice.SecurityId);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return unknown;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<Guid, SecurityPrice>> GetSavedAsync(CancellationToken cancellationToken) =>
        await dbContext.Set<SecurityPrice>().ToDictionaryAsync(item => item.SecurityId, cancellationToken);

    private void Save(
        Dictionary<Guid, SecurityPrice> saved, Guid securityId, decimal price, string currency, DateTimeOffset quotedAt, PriceSource source)
    {
        if (!saved.TryGetValue(securityId, out var item))
        {
            item = new SecurityPrice { SecurityId = securityId, Currency = currency };
            saved.Add(securityId, item);
            dbContext.Add(item);
        }

        (item.Price, item.Currency, item.QuotedAt, item.CheckedAt, item.Source) = (price, currency, quotedAt, DateTimeOffset.UtcNow, source);
    }

    private async Task UpdateRatesAsync(IEnumerable<SecurityPrice> prices, bool isNeeded, CancellationToken cancellationToken)
    {
        var planned = await dbContext.Set<SellPlan>().Select(item => item.Currency).Distinct().ToListAsync(cancellationToken);
        var currencies = prices.Select(item => item.Currency).Concat(planned).Where(item => item != "GBP").ToHashSet();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var known = await dbContext.Set<FxRate>().Where(item => item.RateDate == today).Select(item => item.Currency).ToListAsync(cancellationToken);
        if (currencies.Count == 0 || (!isNeeded && currencies.IsSubsetOf(known)))
        {
            return;
        }

        foreach (var (currency, date, rateToGbp) in await provider.GetRatesAsync(currencies, cancellationToken))
        {
            var rate = await dbContext.Set<FxRate>()
                .SingleOrDefaultAsync(item => item.Currency == currency && item.RateDate == date, cancellationToken);
            if (rate is null)
            {
                rate = new FxRate { Currency = currency, RateDate = date };
                dbContext.Add(rate);
            }

            rate.RateToGbp = rateToGbp;
        }
    }

    /// <summary>Adds the market rates of the days of foreign trades. Asked once, because old rates don't change.</summary>
    private async Task AddPastRatesAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var missing in (await estimator.GetMissingRatesAsync(cancellationToken)).Where(item => item.Date < today).ToLookup(item => item.Currency, item => item.Date))
        {
            // A trade on a day without a rate gets the last one before it.
            var rates = await provider.GetPastRatesAsync(missing.Key, missing.Min().AddDays(-7), missing.Max(), cancellationToken);
            dbContext.AddRange(missing
                .Select(date => (Date: date, Rate: rates.LastOrDefault(rate => rate.Date <= date)))
                .Where(item => item.Rate is not null)
                .Select(item => new FxRate { Currency = missing.Key, RateDate = item.Date, RateToGbp = item.Rate!.RateToGbp }));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>Where the price of a company comes from: a ticker, or a price that the user typed in with its currency.</summary>
public sealed record PriceChoice(Guid SecurityId, string? Ticker = null, decimal? Price = null, string? Currency = null);
