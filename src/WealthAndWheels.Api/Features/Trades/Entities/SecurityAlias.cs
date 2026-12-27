using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>Another name of a security: what one broker calls it, or an old name the user added.</summary>
public sealed class SecurityAlias : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid SecurityId { get; set; }

    /// <summary>Null for a name the user added.</summary>
    public Guid? BrokerId { get; set; }

    public required string Name { get; set; }
}
