using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Sorting;

/// <summary>
/// Sorts payments with the user's shop rules. Which rule wins is explained in docs/modules/expenses.md#shop-rules.
/// </summary>
public sealed class ShopRuleMatcher(IEnumerable<ShopRule> rules)
{
    // A longer text is rarely part of another word, but "INN" would also find "INNER".
    private const int ShortTextLength = 3;

    private readonly List<ShopRule> _longestFirst = [.. rules.OrderByDescending(rule => rule.MatchText.Length)];

    /// <summary>
    /// Gives the payment the shop, type and category of its rule. Without a rule it goes back to "to sort".
    /// A choice made by hand is never changed.
    /// </summary>
    public void Sort(Payment payment)
    {
        if (payment.IsSetByHand)
        {
            return;
        }

        var rule = Find(payment.Description);
        payment.ShopName = rule?.ShopName;
        payment.Type = rule?.Type ?? PaymentType.Spending;
        payment.CategoryId = rule?.CategoryId;
    }

    /// <summary>The rule whose text comes first in the description. If two start at the same place, the longer one.</summary>
    public ShopRule? Find(string description)
    {
        ShopRule? best = null;
        var bestStart = int.MaxValue;
        foreach (var rule in _longestFirst)
        {
            var start = FindStart(description, rule.MatchText);
            if (start >= 0 && start < bestStart)
            {
                (best, bestStart) = (rule, start);
            }
        }

        return best;
    }

    /// <returns>Where the text starts, or -1. It must start a word, and a short text must be a whole word.</returns>
    private static int FindStart(string description, string text)
    {
        var start = description.IndexOf(text, StringComparison.OrdinalIgnoreCase);
        while (start >= 0)
        {
            var end = start + text.Length;
            if (IsWordEdge(description, start) && (text.Length > ShortTextLength || IsWordEdge(description, end)))
            {
                return start;
            }

            start = description.IndexOf(text, start + 1, StringComparison.OrdinalIgnoreCase);
        }

        return -1;
    }

    /// <summary>False only between two letters or digits.</summary>
    private static bool IsWordEdge(string description, int index) =>
        index == 0 || index == description.Length
        || !char.IsLetterOrDigit(description[index - 1]) || !char.IsLetterOrDigit(description[index]);
}
