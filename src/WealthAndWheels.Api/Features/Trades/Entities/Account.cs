using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>One account at a broker. Shares, profit and cash are kept separate for each account.</summary>
public sealed class Account : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid BrokerId { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }

    public string? Note { get; set; }

    public AccountType AccountType { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<AccountType>))]
public enum AccountType
{
    Isa,
    LifetimeIsa,
}
