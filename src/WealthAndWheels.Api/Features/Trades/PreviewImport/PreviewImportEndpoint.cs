using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Features.Trades.Importing;

namespace WealthAndWheels.Api.Features.Trades.PreviewImport;

/// <summary>Shows what an import would save. Saves nothing.</summary>
public sealed class PreviewImportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/imports/preview", HandleAsync)
            .WithName("PreviewImport")
            .WithValidation<ImportRequest>();

    private static async Task<Results<Ok<ImportPreviewResponse>, NotFound, ValidationProblem>> HandleAsync(
        ImportRequest request, ImportPlanner planner, CompanyMatcher companies, CancellationToken cancellationToken)
    {
        try
        {
            return await planner.PlanAsync(request, cancellationToken) is { } plan
                ? TypedResults.Ok(ToResponse(plan, await companies.FindUnknownAsync(request.AccountId, plan, cancellationToken)))
                : TypedResults.NotFound();
        }
        catch (ImportFileException exception)
        {
            return TradesRules.FileProblem(exception);
        }
    }

    private static ImportPreviewResponse ToResponse(ImportPlan plan, List<UnknownCompany> unknownCompanies) => new(
        [.. plan.Files.Select(file => new PreviewFileResponse(file.Name, file.Content.PeriodStartDate, file.Content.PeriodEndDate))],
        [.. plan.Files.SelectMany(file => file.Rows
            .Select(row => new PreviewRowResponse(
                file.Name, row.Transaction.LineNumber, row.Status, row.Message, row.Transaction.Type.ToString(), row.Transaction.TradeDate,
                row.Transaction.Security?.Name, row.Transaction.Quantity, row.Transaction.AmountGbp))
            .Concat(file.Content.Problems.Select(problem => new PreviewRowResponse(
                file.Name, problem.LineNumber, problem.IsCompanyEvent ? ImportRowStatus.CompanyEvent : ImportRowStatus.Problem,
                problem.Message, null, null, null, null, null)))
            .OrderBy(row => row.LineNumber))],
        plan.Gaps,
        plan.MissingFiles,
        unknownCompanies);
}
