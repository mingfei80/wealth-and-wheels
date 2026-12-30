using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetReminders;

/// <param name="Reminders">One page of what is to do, or of the archive.</param>
/// <param name="DueCount">How many are overdue or due soon, on all pages.</param>
public sealed record RemindersResponse(PagedList<ReminderResponse> Reminders, int DueCount);

public sealed record ReminderResponse(
    Guid Id,
    Guid? SecurityId,
    string? SecurityName,
    string Text,
    DateOnly? DueDate,
    bool IsDateGuess,
    ReminderPlan? Plan,
    string? Comment,
    ReminderStatus Status)
{
    /// <summary>Null when no shares of the company are held, or when the prices weren't asked for.</summary>
    public SharePricesResponse? Prices { get; init; }
}

/// <summary>For one share, in the currency of the shares. The average is what the shares that are still held cost, in all accounts together.</summary>
/// <param name="Currency">Of both prices.</param>
/// <param name="Price">The last known price. Null when there is none.</param>
/// <param name="IsOld">The last known price is more than a week old.</param>
/// <param name="AveragePrice">Null when the price of a buy isn't known in this currency.</param>
/// <param name="IsAverageEstimated">The price of a buy is an estimate.</param>
/// <param name="ProfitPercent">The unrealised profit ÷ the cost, without dividends. Null when one of the prices isn't known.</param>
public sealed record SharePricesResponse(
    string Currency, decimal? Price, bool IsOld, decimal? AveragePrice, bool IsAverageEstimated, decimal? ProfitPercent);

[JsonConverter(typeof(JsonStringEnumConverter<ReminderStatus>))]
public enum ReminderStatus
{
    /// <summary>The date is before today.</summary>
    Overdue,

    /// <summary>Today, or in the next 7 days.</summary>
    DueSoon,
    Later,
    NoDate,
    Done,
}
