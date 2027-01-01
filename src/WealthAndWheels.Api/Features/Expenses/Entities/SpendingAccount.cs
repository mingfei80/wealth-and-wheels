using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

/// <summary>A card, bank account or wallet that money is spent from, or cash.</summary>
public sealed class SpendingAccount : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    /// <summary>Null for cash, which is typed by hand.</summary>
    public StatementFormat? FileFormat { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Note { get; set; }

    public SpendingAccountType AccountType { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<SpendingAccountType>))]
public enum SpendingAccountType
{
    CreditCard,
    Bank,
    Wallet,
    Cash,
}

/// <summary>The layout of a statement file. The codes are described in docs/modules/expenses.md#importing.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<StatementFormat>))]
public enum StatementFormat
{
    E0,
    E1,
    E2,
    E3,
    E4,
    E5,
}
