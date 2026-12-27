using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateCompanyEvent;

/// <summary>Fields that the type doesn't use are ignored; see <see cref="CompanyEvent"/>.</summary>
public sealed record CreateCompanyEventRequest(
    CompanyEventType Type,
    Guid SecurityId,
    DateOnly EffectiveDate,
    decimal? SharesBefore = null,
    decimal? SharesAfter = null,
    Guid? NewSecurityId = null,
    Guid? CashAccountTransactionId = null,
    decimal? Quantity = null,
    string? Note = null);
