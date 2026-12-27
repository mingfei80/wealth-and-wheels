using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetSales;

/// <summary>
/// Has a transaction or a company event, never both. The figures are the calculated ones; the approved profit differs
/// when the sale needs a review. A sale with a warning doesn't add up, so it can't be approved.
/// </summary>
public sealed record SaleResponse(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string SecurityName,
    Guid? TransactionId,
    Guid? CompanyEventId,
    DateOnly SaleDate,
    decimal Quantity,
    decimal ProceedsGbp,
    decimal CostGbp,
    decimal ProfitGbp,
    int DaysHeld,
    SaleStatus Status,
    decimal? ApprovedProfitGbp,
    bool HasWarning);
