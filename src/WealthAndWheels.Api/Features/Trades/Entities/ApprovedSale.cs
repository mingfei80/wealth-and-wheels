using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>The figures of a sale at the moment the user approved it. If the calculation later differs, the sale needs a review.</summary>
public sealed class ApprovedSale : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid AccountId { get; set; }

    /// <summary>The sell. Null when the sale comes from a company event.</summary>
    public Guid? AccountTransactionId { get; set; }

    public AccountTransaction? AccountTransaction { get; set; }

    /// <summary>The buyout or write-off. A write-off can be a sale in several accounts.</summary>
    public Guid? CompanyEventId { get; set; }

    public CompanyEvent? CompanyEvent { get; set; }

    public DateOnly SaleDate { get; set; }

    public decimal Quantity { get; set; }

    public decimal ProceedsGbp { get; set; }

    public decimal CostGbp { get; set; }

    public int DaysHeld { get; set; }

    public DateTimeOffset ApprovedAt { get; set; }
}
