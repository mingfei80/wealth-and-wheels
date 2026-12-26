using System.Text.Json.Serialization;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>What an import would do.</summary>
public sealed record ImportPlan(IReadOnlyList<PlannedFile> Files, IReadOnlyList<ImportGap> Gaps);

public sealed record PlannedFile(string Name, string Hash, BrokerFile Content, IReadOnlyList<PlannedRow> Rows);

public sealed record PlannedRow(FileTransaction Transaction, ImportRowStatus Status, string? Message = null);

/// <summary>Dates between two files that no file covers.</summary>
public sealed record ImportGap(DateOnly AfterDate, DateOnly BeforeDate);

[JsonConverter(typeof(JsonStringEnumConverter<ImportRowStatus>))]
public enum ImportRowStatus
{
    New,
    AlreadySaved,

    /// <summary>Not saved, and the message says why.</summary>
    Problem,
}
