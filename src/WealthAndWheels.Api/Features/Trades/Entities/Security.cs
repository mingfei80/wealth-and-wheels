using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>One company or fund. Each share class is a separate security.</summary>
public sealed class Security : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public required string Name { get; set; }

    public string? Ticker { get; set; }

    public string? Isin { get; set; }

    public required string QuoteCurrency { get; set; }

    public DateOnly? DelistedDate { get; set; }

    public List<SecurityAlias> Aliases { get; } = [];
}
