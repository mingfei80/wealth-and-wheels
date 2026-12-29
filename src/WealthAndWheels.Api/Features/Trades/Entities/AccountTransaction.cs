using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>One thing that happened in an account: a trade, or cash moving in or out.</summary>
public sealed class AccountTransaction : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid AccountId { get; set; }

    public Account Account { get; set; } = null!;

    /// <summary>Null for cash rows, such as deposits.</summary>
    public Guid? SecurityId { get; set; }

    public Security? Security { get; set; }

    /// <summary>The imported file this came from. Null when typed in by hand.</summary>
    public Guid? ImportBatchId { get; set; }

    public TransactionType Type { get; set; }

    public DateOnly TradeDate { get; set; }

    public DateOnly? SettleDate { get; set; }

    /// <summary>Always positive. <see cref="Type"/> says whether shares came in or went out.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>In major units (pounds, not pence) of <see cref="PriceCurrency"/>.</summary>
    public decimal? UnitPrice { get; set; }

    public string? PriceCurrency { get; set; }

    /// <summary>Typed in by the user. For display only: no figure in pounds uses it.</summary>
    public decimal? DisplayPriceUsd { get; set; }

    public decimal? FxRateToGbp { get; set; }

    /// <summary>Zero or more. Already included in <see cref="AmountGbp"/>.</summary>
    public decimal FeesGbp { get; set; }

    /// <summary>The cash movement after fees: negative when cash leaves the account.</summary>
    public decimal AmountGbp { get; set; }

    /// <summary>The broker's own reference, used to find rows that are already saved.</summary>
    public string? SourceReference { get; set; }

    /// <summary>SHA-256 of the row's content as hex, for rows without a reference.</summary>
    public string? RowHash { get; set; }

    /// <summary>The imported values as JSON, kept when the user corrects a row.</summary>
    public string? OriginalValues { get; set; }

    public string? Note { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<TransactionType>))]
public enum TransactionType
{
    Buy,
    Sell,
    Dividend,
    Interest,
    Fee,
    Tax,
    Bonus,
    Deposit,
    Withdrawal,

    /// <summary>Cash for shares the company took back, for example in a takeover. A company event removes the shares.</summary>
    CompanyPayment,
}
