namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>
/// Where live prices and exchange rates come from. Every method throws a <see cref="PriceProviderException"/> when the
/// provider doesn't answer.
/// </summary>
public interface IPriceProvider
{
    /// <summary>The latest price of each ticker. A ticker that the provider doesn't know is left out.</summary>
    Task<IReadOnlyDictionary<string, Quote>> GetQuotesAsync(IReadOnlyCollection<string> tickers, CancellationToken cancellationToken);

    /// <summary>Companies and funds that match a name or an ISIN, best match first.</summary>
    Task<IReadOnlyList<Quote>> SearchAsync(string text, CancellationToken cancellationToken);

    /// <summary>The latest rate of each currency. A currency that the provider doesn't know is left out.</summary>
    Task<IReadOnlyList<DailyRate>> GetRatesAsync(IReadOnlyCollection<string> currencies, CancellationToken cancellationToken);

    /// <summary>The average rate of every trading day in a period, oldest first.</summary>
    Task<IReadOnlyList<DailyRate>> GetPastRatesAsync(string currency, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);
}

/// <summary>A price in major units (pounds, not pence).</summary>
public sealed record Quote(string Ticker, string Name, string Exchange, decimal Price, string Currency, DateTimeOffset QuotedAt);

public sealed record DailyRate(string Currency, DateOnly Date, decimal RateToGbp);

public sealed class PriceProviderException(string message, Exception innerException) : Exception(message, innerException);
