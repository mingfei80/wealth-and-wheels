using System.Net;
using System.Text.Json;
using Polly;

namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>
/// Yahoo Finance. It is free and needs no key, but it is unofficial and may change. Only tickers, currencies and search
/// texts are sent, never what the user holds or paid.
/// </summary>
public sealed class YahooPriceProvider(HttpClient httpClient) : IPriceProvider
{
    public static readonly Uri BaseAddress = new("https://query1.finance.yahoo.com");

    /// <summary>Yahoo answers more tickers in one request with an error.</summary>
    private const int MaxTickers = 20;

    private static readonly TimeZoneInfo _london = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    private static readonly string[] _shareTypes = ["EQUITY", "ETF", "MUTUALFUND"];

    public async Task<IReadOnlyDictionary<string, Quote>> GetQuotesAsync(
        IReadOnlyCollection<string> tickers, CancellationToken cancellationToken)
    {
        var quotes = new Dictionary<string, Quote>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in tickers.Distinct(StringComparer.OrdinalIgnoreCase).Chunk(MaxTickers))
        {
            var answer = await GetAsync<PriceAnswer>(
                $"/v7/finance/spark?range=1d&interval=1d&symbols={Uri.EscapeDataString(string.Join(',', batch))}", cancellationToken);
            foreach (var item in answer?.Spark?.Result ?? [])
            {
                // Without a price, or with a price of zero, there is nothing to show.
                if (item.Response is [{ Meta: { Currency: { } currency, RegularMarketPrice: > 0, RegularMarketTime: { } time } meta }, ..])
                {
                    var price = PriceConverter.Convert(meta.RegularMarketPrice.Value, currency);
                    quotes[item.Symbol] = new Quote(
                        item.Symbol, meta.LongName ?? meta.ShortName ?? item.Symbol, meta.FullExchangeName ?? "",
                        price.Amount, price.Currency, DateTimeOffset.FromUnixTimeSeconds(time));
                }
            }
        }

        return quotes;
    }

    public async Task<IReadOnlyList<Quote>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        var answer = await GetAsync<SearchAnswer>(
            $"/v1/finance/search?quotesCount=8&newsCount=0&q={Uri.EscapeDataString(text)}", cancellationToken);
        string[] tickers = [.. (answer?.Quotes ?? []).Where(item => _shareTypes.Contains(item.QuoteType)).Select(item => item.Symbol)];

        // The search doesn't say the price or the currency.
        var quotes = await GetQuotesAsync(tickers, cancellationToken);
        return [.. tickers.Where(quotes.ContainsKey).Select(ticker => quotes[ticker])];
    }

    public async Task<IReadOnlyList<DailyRate>> GetRatesAsync(IReadOnlyCollection<string> currencies, CancellationToken cancellationToken)
    {
        // Dollars for 1 pound, and not pounds for 1 dollar: only four decimals are given, which is too few for small currencies.
        var quotes = await GetQuotesAsync([.. currencies.Select(currency => $"GBP{currency}=X")], cancellationToken);
        return [.. quotes.Values.Select(quote =>
            new DailyRate(quote.Currency, DateOnly.FromDateTime(quote.QuotedAt.UtcDateTime), Math.Round(1 / quote.Price, 10)))];
    }

    public async Task<IReadOnlyList<DailyRate>> GetPastRatesAsync(
        string currency, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        var answer = await GetAsync<HistoryAnswer>(
            $"/v8/finance/chart/GBP{Uri.EscapeDataString(currency)}=X?interval=1d&period1={GetSeconds(startDate)}&period2={GetSeconds(endDate.AddDays(1))}",
            cancellationToken);
        var rates = new List<DailyRate>();
        if (answer?.Chart?.Result is [{ Timestamp: { } days, Indicators.Quote: [{ High: { } highs, Low: { } lows }, ..] }, ..])
        {
            foreach (var (day, high, low) in days.Zip(highs, lows))
            {
                // A holiday has no prices. The middle of the day's highest and lowest rate is closest to most trades.
                if (high > 0 && low > 0)
                {
                    // A day starts at midnight in London, which is 23:00 UTC in summer.
                    var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(day), _london).DateTime);
                    rates.Add(new DailyRate(currency, date, Math.Round(2 / (high.Value + low.Value), 10)));
                }
            }
        }

        return rates;

        static long GetSeconds(DateOnly date) => new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
    }

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken) where T : class
    {
        try
        {
            using var response = await httpClient.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);

            // None of the tickers exist.
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or ExecutionRejectedException)
        {
            throw new PriceProviderException("Yahoo Finance doesn't answer, or its answer has changed.", exception);
        }
    }

    // The parts of the answers that are used.
    private sealed record PriceAnswer(PriceResult? Spark);

    private sealed record PriceResult(IReadOnlyList<PriceItem>? Result);

    private sealed record PriceItem(string Symbol, IReadOnlyList<PriceItemResponse>? Response);

    private sealed record PriceItemResponse(PriceMeta? Meta);

    private sealed record PriceMeta(
        string? Currency, decimal? RegularMarketPrice, long? RegularMarketTime, string? LongName, string? ShortName, string? FullExchangeName);

    private sealed record HistoryAnswer(HistoryResult? Chart);

    private sealed record HistoryResult(IReadOnlyList<HistoryItem>? Result);

    private sealed record HistoryItem(IReadOnlyList<long>? Timestamp, HistoryIndicators? Indicators);

    private sealed record HistoryIndicators(IReadOnlyList<HistoryPrices>? Quote);

    private sealed record HistoryPrices(IReadOnlyList<decimal?>? High, IReadOnlyList<decimal?>? Low);

    private sealed record SearchAnswer(IReadOnlyList<SearchItem>? Quotes);

    private sealed record SearchItem(string Symbol, string? QuoteType);
}
