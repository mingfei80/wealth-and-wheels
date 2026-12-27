namespace WealthAndWheels.Api.Features.Trades.PreviewCompanyEvent;

/// <summary>The shares held today, before and after the event is saved.</summary>
public sealed record HoldingChangeResponse(string AccountCode, string SecurityName, decimal QuantityBefore, decimal QuantityAfter);
