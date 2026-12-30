using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>A note in the user's own words, so an important date isn't missed.</summary>
public sealed class Reminder : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    /// <summary>Null for a general reminder.</summary>
    public Guid? SecurityId { get; set; }

    public Security? Security { get; set; }

    public required string Text { get; set; }

    public DateOnly? DueDate { get; set; }

    /// <summary>The company hasn't confirmed the date.</summary>
    public bool IsDateGuess { get; set; }

    public ReminderPlan? Plan { get; set; }

    /// <summary>What the user did about it.</summary>
    public string? Comment { get; set; }

    /// <summary>Null while it is still to do.</summary>
    public DateTimeOffset? DoneAt { get; set; }
}

/// <summary>What the user thinks of doing with the shares. Only a label: nothing is calculated from it.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReminderPlan>))]
public enum ReminderPlan
{
    Sell,
    SellHalf,
    Keep,
    Wait,
    Gamble,
    NotDecided,
}
