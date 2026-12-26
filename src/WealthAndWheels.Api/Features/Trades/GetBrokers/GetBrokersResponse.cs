using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetBrokers;

public sealed record BrokerResponse(Guid Id, string Code, string Name, IReadOnlyList<AccountResponse> Accounts);

public sealed record AccountResponse(Guid Id, string Code, string Name, AccountType AccountType, string? Note, DateOnly? ImportedToDate);
