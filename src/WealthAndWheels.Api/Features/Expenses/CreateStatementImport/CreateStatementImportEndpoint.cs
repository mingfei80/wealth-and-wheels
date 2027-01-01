using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Importing;

namespace WealthAndWheels.Api.Features.Expenses.CreateStatementImport;

/// <summary>Reads the files again and saves the new payments, all together or not at all.</summary>
public sealed class CreateStatementImportEndpoint : IEndpoint
{
    // Two imports at the same time would both see a payment as new, and it would count twice.
    private static readonly SemaphoreSlim _oneAtATime = new(1, 1);

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/imports", HandleAsync)
            .WithName("CreateStatementImport")
            .WithValidation<StatementImportRequest>();

    private static async Task<Results<Ok<CreateStatementImportResponse>, NotFound, ValidationProblem>> HandleAsync(
        StatementImportRequest request, StatementPlanner planner, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            if (await planner.PlanAsync(request, cancellationToken) is not { } plan)
            {
                return TypedResults.NotFound();
            }

            foreach (var file in plan.Files)
            {
                var import = new StatementImport
                {
                    SpendingAccountId = request.SpendingAccountId,
                    FileHash = file.Hash,
                    PeriodStartDate = file.PeriodStartDate,
                    PeriodEndDate = file.PeriodEndDate,
                    ImportedAt = DateTimeOffset.UtcNow,
                };
                dbContext.Add(import);
                dbContext.AddRange(file.Rows
                    .Where(row => row.Status == PaymentRowStatus.New)
                    .Select(row => ToEntity(row.Payment!, import)));
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return TypedResults.Ok(new CreateStatementImportResponse(
                plan.Files.Sum(file => file.Rows.Count(row => row.Status == PaymentRowStatus.New))));
        }
        catch (ImportFileException exception)
        {
            return ExpensesRules.FileProblem(exception);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private static Payment ToEntity(FilePayment payment, StatementImport import) => new()
    {
        SpendingAccountId = import.SpendingAccountId,
        StatementImportId = import.Id,
        PaymentDate = payment.PaymentDate,
        Description = payment.Description,
        AmountGbp = payment.AmountGbp,
        Type = PaymentType.Spending,
        SourceCategory = payment.SourceCategory,
        SourceReference = payment.SourceReference,
        RowHash = payment.RowHash,
    };
}
