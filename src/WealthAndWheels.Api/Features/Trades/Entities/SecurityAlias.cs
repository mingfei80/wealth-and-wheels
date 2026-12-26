using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>What one broker calls a security.</summary>
public sealed class SecurityAlias : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid SecurityId { get; set; }

    public Guid BrokerId { get; set; }

    public required string Name { get; set; }
}
