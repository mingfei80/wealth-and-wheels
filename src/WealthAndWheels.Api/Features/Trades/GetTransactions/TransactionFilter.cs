using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetTransactions;

/// <summary>Every filter is optional. Both dates are included.</summary>
public sealed record TransactionFilter(
    Guid? AccountId = null,
    Guid? SecurityId = null,
    TransactionType? Type = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null);
