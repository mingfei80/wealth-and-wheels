using WealthAndWheels.Api.Features.Expenses.Importing;

namespace WealthAndWheels.Api.Features.Expenses.PreviewStatementImport;

public sealed record StatementPreviewResponse(IReadOnlyList<StatementPreviewRow> Rows);

/// <summary>One line of a file. Only the message is set when the line can't be read.</summary>
public sealed record StatementPreviewRow(
    string FileName, int LineNumber, PaymentRowStatus Status, string? Message, DateOnly? PaymentDate, string? Description, decimal? AmountGbp);
