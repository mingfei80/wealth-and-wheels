using System.Text.Json.Serialization;

namespace WealthAndWheels.Api.Features.Trades.GetCurrent;

public sealed record CurrentFilter(CurrentGrouping GroupBy = CurrentGrouping.Company, Guid? AccountId = null);

[JsonConverter(typeof(JsonStringEnumConverter<CurrentGrouping>))]
public enum CurrentGrouping
{
    Company,
    Account,
}
