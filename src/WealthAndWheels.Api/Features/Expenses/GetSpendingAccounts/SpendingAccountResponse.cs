using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetSpendingAccounts;

public sealed record SpendingAccountResponse(
    Guid Id, string Name, SpendingAccountType AccountType, StatementFormat? FileFormat, string? Note);
