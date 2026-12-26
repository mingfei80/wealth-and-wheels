namespace WealthAndWheels.Api.Features.Trades.GetSecurities;

public sealed record SecurityResponse(Guid Id, string Name, string? Ticker, string? Isin, string QuoteCurrency);
