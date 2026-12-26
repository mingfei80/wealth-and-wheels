using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetTransactions;

public sealed record TransactionResponse(
    Guid Id,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    Guid? SecurityId,
    string? SecurityName,
    TransactionType Type,
    DateOnly TradeDate,
    decimal? Quantity,
    decimal? UnitPrice,
    string? PriceCurrency,
    decimal? DisplayPriceUsd,
    decimal FeesGbp,
    decimal AmountGbp,
    string? Note,
    bool IsManual);
