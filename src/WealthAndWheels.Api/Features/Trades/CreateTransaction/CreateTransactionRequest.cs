using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.CreateTransaction;

/// <summary>A transaction typed in by the user. The amount is the total after fees, always positive: the type gives the direction.</summary>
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
