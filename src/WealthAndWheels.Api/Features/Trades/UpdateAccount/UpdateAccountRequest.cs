using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.UpdateAccount;

public sealed record UpdateAccountRequest(string Code, string Name, AccountType AccountType, string? Note = null);
