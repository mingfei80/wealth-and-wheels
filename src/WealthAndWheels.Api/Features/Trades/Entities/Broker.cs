using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>A broker. Its code picks the import file reader. Its name is private: never put a real one in the repo.</summary>
public sealed class Broker : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public required string Code { get; set; }

    public required string Name { get; set; }

    public List<Account> Accounts { get; } = [];
}
