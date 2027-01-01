using System.Text.Json.Serialization;
using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>What an import would do.</summary>
public sealed record StatementPlan(IReadOnlyList<PlannedStatement> Files, IReadOnlyList<ImportGap> Gaps);

/// <summary>A file, and the dates for which it has every payment.</summary>
public sealed record PlannedStatement(
    string Name, string Hash, DateOnly PeriodStartDate, DateOnly PeriodEndDate, IReadOnlyList<PlannedPayment> Rows);

/// <summary>One line of a file. It has no payment when it can't be read.</summary>
public sealed record PlannedPayment(int LineNumber, PaymentRowStatus Status, FilePayment? Payment = null, string? Message = null);

[JsonConverter(typeof(JsonStringEnumConverter<PaymentRowStatus>))]
public enum PaymentRowStatus
{
    New,
    AlreadySaved,

    /// <summary>Not saved: older than <see cref="ExpensesRules.FirstStatementDate"/>.</summary>
    TooEarly,

    /// <summary>Not saved, and the message says why.</summary>
    Problem,
}
