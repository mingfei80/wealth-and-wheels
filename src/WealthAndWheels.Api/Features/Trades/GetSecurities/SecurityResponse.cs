namespace WealthAndWheels.Api.Features.Trades.GetSecurities;

public sealed record SecurityResponse(
    Guid Id,
    string Name,
    string? Ticker,
    string? Isin,
    string QuoteCurrency,
    int TransactionCount,
    IReadOnlyList<SecurityNameResponse> OtherNames);

/// <summary>The broker that uses the name, or null when the user added it.</summary>
public sealed record SecurityNameResponse(Guid Id, string Name, string? BrokerCode);
