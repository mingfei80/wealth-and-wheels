using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

/// <summary>One row of a statement, or cash typed in by hand. Totals add up these rows and nothing else.</summary>
public sealed class Payment : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid SpendingAccountId { get; set; }

    public SpendingAccount SpendingAccount { get; set; } = null!;

    /// <summary>The imported file this came from. Null when typed in by hand.</summary>
    public Guid? StatementImportId { get; set; }

    public DateOnly PaymentDate { get; set; }

    /// <summary>The text on the statement. For a bank transfer, it can be a person's name.</summary>
    public required string Description { get; set; }

    /// <summary>The name from the shop rule. Null shows the description.</summary>
    public string? ShopName { get; set; }

    /// <summary>Positive when money goes out, negative when it comes in.</summary>
    public decimal AmountGbp { get; set; }

    /// <summary>An imported payment is <see cref="PaymentType.Spending"/> until it is sorted.</summary>
    public PaymentType Type { get; set; }

    /// <summary>Only for <see cref="PaymentType.Spending"/>. Null there means it still has to be sorted.</summary>
    public Guid? CategoryId { get; set; }

    public Category? Category { get; set; }

    /// <summary>True when the user chose the type and category of this payment. Shop rules then leave it alone.</summary>
    public bool IsSetByHand { get; set; }

    /// <summary>The user's own note, such as why this payment isn't spending.</summary>
    public string? Note { get; set; }

    /// <summary>The category or kind of payment in the file, if it has one. It only helps with sorting.</summary>
    public string? SourceCategory { get; set; }

    /// <summary>The bank's own reference, used to find rows that are already saved. Only when no two payments share one.</summary>
    public string? SourceReference { get; set; }

    /// <summary>SHA-256 of the row's content as hex, for rows without such a reference.</summary>
    public string? RowHash { get; set; }
}

/// <summary>Only <see cref="Spending"/> counts as spending. The rules are in docs/modules/expenses.md#count-each-pound-once.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PaymentType>))]
public enum PaymentType
{
    /// <summary>Money that leaves the household. A refund is negative spending.</summary>
    Spending,

    /// <summary>Salary, interest, benefits and sales.</summary>
    MoneyIn,

    /// <summary>Between the user's own accounts, such as paying off a card.</summary>
    Moved,

    /// <summary>To or from a broker.</summary>
    Investment,

    /// <summary>Kept in the list, outside every total.</summary>
    Betting,
}
