using System.Text.Json.Serialization;

namespace WealthAndWheels.Api.Features.Trades.GetHistory;

/// <summary>Every filter is optional.</summary>
public sealed record HistoryFilter(
    HistoryGrouping GroupBy = HistoryGrouping.Year, int? Year = null, Guid? AccountId = null, Guid? SecurityId = null)
{
    public bool Includes(DateOnly date, Guid accountId, Guid securityId) =>
        (Year is null || date.Year == Year) && Includes(accountId, securityId);

    public bool Includes(Guid accountId, Guid securityId) =>
        (AccountId is null || accountId == AccountId) && (SecurityId is null || securityId == SecurityId);
}

[JsonConverter(typeof(JsonStringEnumConverter<HistoryGrouping>))]
public enum HistoryGrouping
{
    /// <summary>Calendar years.</summary>
    Year,
    Company,
}
