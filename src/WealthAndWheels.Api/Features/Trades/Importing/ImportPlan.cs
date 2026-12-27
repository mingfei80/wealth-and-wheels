using System.Text.Json.Serialization;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>What an import would do.</summary>
public sealed record ImportPlan(IReadOnlyList<PlannedFile> Files, IReadOnlyList<ImportGap> Gaps, IReadOnlyList<MissingFile> MissingFiles);

public sealed record PlannedFile(string Name, string Hash, BrokerFile Content, IReadOnlyList<PlannedRow> Rows);

public sealed record PlannedRow(FileTransaction Transaction, ImportRowStatus Status, string? Message = null);

/// <summary>Dates between two files that no file covers.</summary>
public sealed record ImportGap(DateOnly AfterDate, DateOnly BeforeDate);

/// <summary>Payments between these dates are also in this kind of file, but no such file covers them all.</summary>
public sealed record MissingFile(FileKind Kind, DateOnly FromDate, DateOnly ToDate);

[JsonConverter(typeof(JsonStringEnumConverter<ImportRowStatus>))]
public enum ImportRowStatus
{
    New,
    AlreadySaved,

    /// <summary>Not saved, and the message says why.</summary>
    Problem,

    /// <summary>A split or merger, for example. Not saved: company events are recorded on their own screen.</summary>
    CompanyEvent,
}
