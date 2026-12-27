using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetHoldings;

/// <summary>The last two are warnings; see <see cref="Holding"/>.</summary>
public sealed record HoldingResponse(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    Guid SecurityId,
    string SecurityName,
    decimal Quantity,
    DateOnly? OversoldDate,
    OpenPayment? OpenPayment);
