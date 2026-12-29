using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>The price at which the user would sell a holding.</summary>
public sealed class SellPlan : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid AccountId { get; set; }

    public Guid SecurityId { get; set; }

    /// <summary>For one share, in major units (pounds, not pence) of <see cref="Currency"/>.</summary>
    public decimal TargetPrice { get; set; }

    public required string Currency { get; set; }
}
