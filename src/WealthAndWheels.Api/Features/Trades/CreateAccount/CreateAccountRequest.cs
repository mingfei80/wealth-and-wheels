using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateAccount;

public sealed record CreateAccountRequest(Guid BrokerId, string Code, string Name, AccountType AccountType, string? Note = null);
