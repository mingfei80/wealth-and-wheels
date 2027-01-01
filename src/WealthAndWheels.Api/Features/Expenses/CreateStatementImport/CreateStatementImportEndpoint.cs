using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Importing;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.CreateStatementImport;

/// <summary>Reads the files again, and sorts and saves the new payments, all together or not at all.</summary>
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

            var matcher = new ShopRuleMatcher(await dbContext.Set<ShopRule>().AsNoTracking().ToListAsync(cancellationToken));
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
                foreach (var row in file.Rows.Where(row => row.Status == PaymentRowStatus.New))
                {
                    var payment = ToEntity(row.Payment!, import);
                    matcher.Sort(payment);
                    dbContext.Add(payment);
                }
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
        SourceCategory = payment.SourceCategory,
        SourceReference = payment.SourceReference,
        RowHash = payment.RowHash,
    };
}
