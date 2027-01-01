using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Features.Trades.Importing;

namespace WealthAndWheels.Api.Features.Trades.PreviewImport;

public sealed record ImportPreviewResponse(
    IReadOnlyList<PreviewFileResponse> Files,
    IReadOnlyList<PreviewRowResponse> Rows,
    IReadOnlyList<ImportGap> Gaps,
    IReadOnlyList<MissingFile> MissingFiles,
    IReadOnlyList<UnknownCompany> UnknownCompanies);

public sealed record PreviewFileResponse(string Name, DateOnly PeriodStartDate, DateOnly PeriodEndDate);

/// <summary>One line of a file. Only the message is set when the line can't be read.</summary>
public sealed record PreviewRowResponse(
    string FileName,
    int LineNumber,
    ImportRowStatus Status,
    string? Message,
    string? Type,
    DateOnly? TradeDate,
    string? SecurityName,
    decimal? Quantity,
    decimal? AmountGbp);
