using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.GetCompanyEvents;

/// <summary>The account and amount come from the payment of a buyout.</summary>
public sealed record CompanyEventResponse(
    Guid Id,
    CompanyEventType Type,
    DateOnly EffectiveDate,
    string SecurityName,
    decimal? SharesBefore,
    decimal? SharesAfter,
    string? NewSecurityName,
    Guid? CashAccountTransactionId,
    string? AccountCode,
    decimal? AmountGbp,
    decimal? Quantity,
    string? Note);
