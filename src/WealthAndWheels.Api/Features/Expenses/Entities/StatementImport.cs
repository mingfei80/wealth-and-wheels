using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Expenses.Entities;

/// <summary>One imported statement file and the dates for which it has every payment. The file's name isn't stored: it can contain an account number.</summary>
public sealed class StatementImport : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid SpendingAccountId { get; set; }

    /// <summary>SHA-256 of the file as hex.</summary>
    public required string FileHash { get; set; }

    public DateOnly PeriodStartDate { get; set; }

    public DateOnly PeriodEndDate { get; set; }

    public DateTimeOffset ImportedAt { get; set; }
}
