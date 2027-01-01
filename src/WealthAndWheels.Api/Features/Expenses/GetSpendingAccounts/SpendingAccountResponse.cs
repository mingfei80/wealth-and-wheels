using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetSpendingAccounts;

/// <summary>The next file must start by the day after <paramref name="ImportedToDate"/>.</summary>
public sealed record SpendingAccountResponse(
    Guid Id, string Name, SpendingAccountType AccountType, StatementFormat? FileFormat, string? Note, DateOnly? ImportedToDate);
