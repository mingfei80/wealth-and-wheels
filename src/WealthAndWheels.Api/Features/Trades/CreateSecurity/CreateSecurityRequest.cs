namespace WealthAndWheels.Api.Features.Trades.CreateSecurity;

public sealed record CreateSecurityRequest(string Name, string QuoteCurrency, string? Ticker = null, string? Isin = null);
