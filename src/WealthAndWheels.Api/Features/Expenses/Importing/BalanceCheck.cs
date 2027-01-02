using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>
/// For files that print the balance after each row. If a balance doesn't follow from the one before, a row is missing or
/// was changed. The file is then refused, because nobody knows which payment is wrong.
/// </summary>
public sealed class BalanceCheck
{
    private readonly Dictionary<string, decimal> _balances = [];

    /// <summary>
    /// Call this once for each row that changes the balance, in the order of the file. The change is positive when money
    /// comes in.
    /// </summary>
    /// <exception cref="ImportFileException">The balance doesn't add up.</exception>
    public void Add(int lineNumber, decimal change, decimal balance, string currency = "GBP")
    {
        if (_balances.TryGetValue(currency, out var previous) && previous + change != balance)
        {
            throw new ImportFileException(
                $"The balance on line {lineNumber} doesn't follow from the row before. A row is missing or was changed. Please download the file again.");
        }

        _balances[currency] = balance;
    }
}
