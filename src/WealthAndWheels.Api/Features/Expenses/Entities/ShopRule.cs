using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

/// <summary>Says what a payment is when its description contains a text. Private: a rule can hold a person's name.</summary>
public sealed class ShopRule : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    /// <summary>The text to look for. Capitals don't matter.</summary>
    public required string MatchText { get; set; }

    /// <summary>The name to show. Null for a general word, such as "PARKING": the payment then shows its description.</summary>
    public string? ShopName { get; set; }

    public PaymentType Type { get; set; }

    /// <summary>Only for <see cref="PaymentType.Spending"/>.</summary>
    public Guid? CategoryId { get; set; }
}
