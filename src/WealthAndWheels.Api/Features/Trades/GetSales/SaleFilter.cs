using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetSales;

/// <summary>Every filter is optional.</summary>
public sealed record SaleFilter(int? Year = null, Guid? AccountId = null, SaleStatus? Status = null);
