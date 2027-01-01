using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Features.Expenses.Importing;

namespace WealthAndWheels.Api.Features.Expenses.PreviewStatementImport;

/// <summary>Shows what an import would save. Saves nothing.</summary>
public sealed class PreviewStatementImportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/imports/preview", HandleAsync)
            .WithName("PreviewStatementImport")
            .WithValidation<StatementImportRequest>();

    private static async Task<Results<Ok<StatementPreviewResponse>, NotFound, ValidationProblem>> HandleAsync(
        StatementImportRequest request, StatementPlanner planner, CancellationToken cancellationToken)
    {
        try
        {
            return await planner.PlanAsync(request, cancellationToken) is { } plan
                ? TypedResults.Ok(ToResponse(plan))
                : TypedResults.NotFound();
        }
        catch (ImportFileException exception)
        {
            return ExpensesRules.FileProblem(exception);
        }
    }

    private static StatementPreviewResponse ToResponse(StatementPlan plan) => new(
        [.. plan.Files.Select(file => new StatementPreviewFile(file.Name, file.PeriodStartDate, file.PeriodEndDate))],
        [.. plan.Files.SelectMany(file => file.Rows.Select(row => new StatementPreviewRow(
            file.Name, row.LineNumber, row.Status, row.Message, row.Payment?.PaymentDate, row.Payment?.Description, row.Payment?.AmountGbp)))],
        plan.Gaps);
}
