using System.Globalization;
using System.Text.RegularExpressions;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.SuggestTickers;

/// <summary>
/// Finds the ticker of a company. An ISIN is exact, but most brokers only give a name, and theirs is often longer than the
/// provider's. So the end of the name is dropped, word by word, until something is found.
/// </summary>
public sealed partial class TickerFinder(IPriceProvider provider)
{
    private const int MaxSearches = 6;

    // Brokers write a name without its accents.
    private static readonly StringComparer _sameLetters =
        StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    /// <summary>The best one first. The user confirms it: the same name can be another share class or another listing.</summary>
    public async Task<List<TickerSuggestion>> FindAsync(Security security, CancellationToken cancellationToken)
    {
        if (security.Isin is not null && await provider.SearchAsync(security.Isin, cancellationToken) is { Count: > 0 } exact)
        {
            return ToSuggestions(exact, quote => quote.Currency == security.QuoteCurrency);
        }

        var found = new List<Quote>();
        foreach (var text in GetSearchTexts([security.Name, .. security.Aliases.Select(alias => alias.Name)]).Take(MaxSearches))
        {
            found.AddRange(await provider.SearchAsync(text, cancellationToken));
            if (found.Exists(IsMainListing))
            {
                break;
            }
        }

        return ToSuggestions(found, quote => IsMainListing(quote) && HasSameName(security.Name, quote.Name));

        // A share has listings in many countries. The main one of a US share has no country in its ticker.
        bool IsMainListing(Quote quote) => quote.Currency == security.QuoteCurrency && quote.Currency switch
        {
            "GBP" => quote.Ticker.EndsWith(".L", StringComparison.Ordinal),
            "USD" => !quote.Ticker.Contains('.'),
            _ => true,
        };

        List<TickerSuggestion> ToSuggestions(IEnumerable<Quote> quotes, Func<Quote, bool> isLikely) =>
        [
            .. quotes.DistinctBy(quote => quote.Ticker)
                .Select(quote => new TickerSuggestion(quote.Ticker, quote.Name, quote.Exchange, quote.Price, quote.Currency, isLikely(quote)))
                .OrderByDescending(item => item.IsLikely).ThenByDescending(item => item.Currency == security.QuoteCurrency),
        ];
    }

    /// <summary>"Acme Funds Plc Robotics UCITS ETF (The)" gives "Acme Robotics UCITS ETF", then "Acme Robotics UCITS" and "Acme Robotics".</summary>
    public static IEnumerable<string> GetSearchTexts(IEnumerable<string> names) => names
        .SelectMany(name =>
        {
            var words = GetWords(name);
            var shortest = Math.Min(2, words.Count(word => word.Length > 1));
            return Enumerable.Range(0, Math.Max(1, words.Length - shortest + 1)).Select(dropped => string.Join(' ', words[..^dropped]));
        })
        .Where(text => text.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>Half of the words must be the same, and also the letter of a share class, as in "Acme Inc A".</summary>
    private static bool HasSameName(string name, string otherName)
    {
        var words = GetWords(name.Replace('-', ' ')).ToHashSet(_sameLetters);
        var others = GetWords(otherName.Replace('-', ' ')).ToHashSet(_sameLetters);
        return words.Count(others.Contains) * 2 >= Math.Min(words.Count, others.Count)
            && words.Where(word => word.Length == 1).All(others.Contains);
    }

    private static string[] GetWords(string name) =>
        [.. WordPattern().Matches(IgnoredPattern().Replace(IssuerPattern().Replace(CompanyNames.Clean(name), "$1 "), " ")).Select(match => match.Value)];

    /// <summary>The company that issues an ETF comes before its name: "Acme Funds Plc Robotics UCITS ETF".</summary>
    [GeneratedRegex(@"^(\S+)\b.*? (?:Plc|ICAV) (?=.*\bET[CFP]\b)", RegexOptions.IgnoreCase)]
    private static partial Regex IssuerPattern();

    [GeneratedRegex(@"\([^)]*\)|\b(PLC|Public Limited Company|Inc|Ltd|Limited|Corp|Corporation|Company|Co|NV|SA|AG|The|Class|Accumulation|Acc|Income)\b", RegexOptions.IgnoreCase)]
    private static partial Regex IgnoredPattern();

    [GeneratedRegex(@"[\w&'.-]*\w")]
    private static partial Regex WordPattern();
}

/// <summary>Likely means good enough to be filled in: the name, the currency and the exchange are the expected ones.</summary>
public sealed record TickerSuggestion(string Ticker, string Name, string Exchange, decimal Price, string Currency, bool IsLikely);
