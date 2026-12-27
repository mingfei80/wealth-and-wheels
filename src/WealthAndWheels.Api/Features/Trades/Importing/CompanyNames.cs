using System.Text.RegularExpressions;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Suggests which names mean the same company. Only a suggestion: the user confirms it.</summary>
public static partial class CompanyNames
{
    /// <summary>"Example plc Ordinary 25p Shares" becomes "Example plc".</summary>
    public static string Clean(string name) =>
        ShareDetailsPattern().Replace(name, "").Trim() is { Length: > 0 } cleaned ? cleaned : name;

    /// <summary>Two names with the same key are probably the same company.</summary>
    public static string GetKey(string name) =>
        IgnoredPattern().Replace(Clean(name).ToUpperInvariant(), "");

    [GeneratedRegex(@"( (Ordinary|Ord|Com|USD[\d.]*|GBP[\d.]+|ADS|NPV|Cash Assented|Tender Offer)\b.*| \(US\))$", RegexOptions.IgnoreCase)]
    private static partial Regex ShareDetailsPattern();

    [GeneratedRegex(@"\b(PLC|INC|LTD|LIMITED|CORPORATION|CORP|CO|COM|GROUP|HOLDINGS?|THE)\b|[^A-Z0-9]")]
    private static partial Regex IgnoredPattern();
}
