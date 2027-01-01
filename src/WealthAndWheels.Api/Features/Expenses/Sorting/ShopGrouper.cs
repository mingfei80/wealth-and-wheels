using System.Text.RegularExpressions;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Sorting;

/// <summary>Puts payments without a shop rule together by shop, so that the user is asked once for each shop.</summary>
public static partial class ShopGrouper
{
    // A shorter text, such as "THE", would also fit other shops.
    private const int FewestLetters = 4;

    /// <summary>
    /// The start of a description, up to the first word with a digit: "SHOP A" for "SHOP A 123 TOWN" and for "SHOP A*X1Y2".
    /// The whole description if that start is too short.
    /// </summary>
    public static string SuggestText(string description)
    {
        var start = BeforeTheFirstNumber().Match(description).Groups[1].Value;
        return start.Count(char.IsLetter) >= FewestLetters ? start : description;
    }

    /// <summary>One group for each rule that is needed. A rule with the text of a group sorts all its payments.</summary>
    public static IReadOnlyList<ShopGroup> Group(IEnumerable<Payment> payments)
    {
        List<ShopGroup> groups = [];
        ShopRuleMatcher? matcher = null;

        // In this order, a text comes before the longer ones that start with it, such as "SHOP A" and "SHOP A TOWN".
        foreach (var sameText in payments
            .GroupBy(payment => SuggestText(payment.Description), StringComparer.OrdinalIgnoreCase)
            .OrderBy(sameText => sameText.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (matcher?.Find(sameText.Key) is null)
            {
                groups.Add(new ShopGroup(sameText.Key, []));
                matcher = new ShopRuleMatcher([new ShopRule { MatchText = sameText.Key }]);
            }

            groups[^1].Payments.AddRange(sameText);
        }

        return groups;
    }

    [GeneratedRegex(@"^(.*?)[ *]+[^ *]*\d")]
    private static partial Regex BeforeTheFirstNumber();
}

public sealed record ShopGroup(string MatchText, List<Payment> Payments);
