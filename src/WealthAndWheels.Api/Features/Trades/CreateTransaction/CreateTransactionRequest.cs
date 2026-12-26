using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.CreateTransaction;

/// <summary>
/// A transaction typed in by the user. <paramref name="AmountGbp"/> is the total cash after fees and is always
/// positive: the type says whether it came in or went out.
/// </summary>
public sealed record CreateTransactionRequest(
    Guid AccountId,
    TransactionType Type,
    DateOnly TradeDate,
    decimal AmountGbp,
    decimal FeesGbp = 0,
    Guid? SecurityId = null,
    decimal? Quantity = null,
    EnteredPrice? UnitPrice = null,
    decimal? DisplayPriceUsd = null,
    string? Note = null);

/// <summary>A price as the user reads it, for example 150 pence.</summary>
public sealed record EnteredPrice(decimal Amount, PriceUnit Unit);
