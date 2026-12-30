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
    ReminderStatus Status);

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
