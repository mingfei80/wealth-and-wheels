using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.IntegrationTests.Common;

/// <summary>Takes the place of the real price provider, so tests never use the internet. It knows only what a test adds.</summary>
public sealed class FakePriceProvider : IPriceProvider
{
    public static readonly DateTimeOffset QuotedAt = DateTimeOffset.UtcNow.AddHours(-1);

    public Dictionary<string, Quote> Quotes { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The tickers that each search text finds.</summary>
    public Dictionary<string, string[]> Searches { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, decimal> RatesToGbp { get; } = [];

    /// <summary>Every ticker and search text it was asked for.</summary>
    public List<string> Asked { get; } = [];

    public bool IsDown { get; set; }

    public void AddQuote(string ticker, decimal price, string currency = "GBP", string name = "Made-up plc") =>
        Quotes[ticker] = new Quote(ticker, name, "Made-up exchange", price, currency, QuotedAt);

    public Task<IReadOnlyDictionary<string, Quote>> GetQuotesAsync(IReadOnlyCollection<string> tickers, CancellationToken cancellationToken)
    {
        Ask(tickers);
        return Task.FromResult<IReadOnlyDictionary<string, Quote>>(
            Quotes.Where(item => tickers.Contains(item.Key, StringComparer.OrdinalIgnoreCase)).ToDictionary(StringComparer.OrdinalIgnoreCase));
    }

    public Task<IReadOnlyList<Quote>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        Ask([text]);
        return Task.FromResult<IReadOnlyList<Quote>>([.. Searches.GetValueOrDefault(text, []).Select(ticker => Quotes[ticker])]);
    }

    public Task<IReadOnlyList<DailyRate>> GetRatesAsync(IReadOnlyCollection<string> currencies, CancellationToken cancellationToken)
    {
        Ask([]);
        return Task.FromResult<IReadOnlyList<DailyRate>>(
            [.. RatesToGbp.Where(rate => currencies.Contains(rate.Key)).Select(rate => new DailyRate(rate.Key, DateOnly.FromDateTime(DateTime.UtcNow), rate.Value))]);
    }

    /// <summary>The same rate on every weekday.</summary>
    public Task<IReadOnlyList<DailyRate>> GetPastRatesAsync(string currency, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        Ask([$"{currency} past"]);
        return Task.FromResult<IReadOnlyList<DailyRate>>(RatesToGbp.TryGetValue(currency, out var rate)
            ? [.. Enumerable.Range(0, endDate.DayNumber - startDate.DayNumber + 1).Select(startDate.AddDays)
                .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).Select(date => new DailyRate(currency, date, rate))]
            : []);
    }

    private void Ask(IEnumerable<string> texts)
    {
        if (IsDown)
        {
            throw new PriceProviderException("Made-up failure.", new HttpRequestException());
        }

        Asked.AddRange(texts);
    }
}
