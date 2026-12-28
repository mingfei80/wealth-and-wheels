using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>A finished calendar year. Its approvals can't change until the user removes the lock.</summary>
public sealed class YearLock : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int Year { get; set; }

    public DateTimeOffset LockedAt { get; set; }
}
