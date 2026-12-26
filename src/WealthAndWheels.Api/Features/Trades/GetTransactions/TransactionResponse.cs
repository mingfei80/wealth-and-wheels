using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetTransactions;

public sealed record TransactionResponse(
    Guid Id,
    string AccountCode,
    string AccountName,
    string? SecurityName,
    TransactionType Type,
    DateOnly TradeDate,
    decimal? Quantity,
    decimal? UnitPrice,
    string? PriceCurrency,
    decimal? DisplayPriceUsd,
    decimal FeesGbp,
    decimal AmountGbp,
    string? Note);
