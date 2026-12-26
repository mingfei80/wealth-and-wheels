using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Trades.Entities;

/// <summary>One imported file and the dates it covers. The file's name isn't stored: it can contain an account number.</summary>
public sealed class ImportBatch : IUserOwned
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid AccountId { get; set; }

    public FileKind FileKind { get; set; }

    /// <summary>SHA-256 of the file as hex.</summary>
    public required string FileHash { get; set; }

    public DateOnly PeriodStartDate { get; set; }

    public DateOnly PeriodEndDate { get; set; }

    public DateTimeOffset ImportedAt { get; set; }
}
