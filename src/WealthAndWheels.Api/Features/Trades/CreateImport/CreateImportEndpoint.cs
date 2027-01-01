using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Importing;

namespace WealthAndWheels.Api.Features.Trades.CreateImport;

/// <summary>Reads the files again and saves the new rows, all together or not at all.</summary>
public sealed class CreateImportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/imports", HandleAsync)
            .WithName("CreateImport")
            .WithValidation<ImportRequest>();

    private static async Task<Results<Ok<CreateImportResponse>, NotFound, ValidationProblem>> HandleAsync(
        ImportRequest request, ImportPlanner planner, CompanyMatcher companies, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        ImportPlan? plan;
        Dictionary<string, Guid> securityIds;
        try
        {
            plan = await planner.PlanAsync(request, cancellationToken);
            if (plan is null)
            {
                return TypedResults.NotFound();
            }

            securityIds = await companies.GetOrAddAsync(request, plan, cancellationToken);
        }
        catch (ImportFileException exception)
        {
            return TradesRules.FileProblem(exception);
        }

        foreach (var file in plan.Files)
        {
            var batch = new ImportBatch
            {
                AccountId = request.AccountId,
                FileKind = file.Content.Kind,
                FileHash = file.Hash,
                PeriodStartDate = file.Content.PeriodStartDate,
                PeriodEndDate = file.Content.PeriodEndDate,
                ImportedAt = DateTimeOffset.UtcNow,
            };
            dbContext.Add(batch);
            dbContext.AddRange(file.Rows
                .Where(row => row.Status == ImportRowStatus.New)
                .Select(row => ToEntity(row.Transaction, batch, securityIds)));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new CreateImportResponse(
            plan.Files.Sum(file => file.Rows.Count(row => row.Status == ImportRowStatus.New))));
    }

    private static AccountTransaction ToEntity(FileTransaction row, ImportBatch batch, Dictionary<string, Guid> securityIds) => new()
    {
        AccountId = batch.AccountId,
        ImportBatchId = batch.Id,
        SecurityId = row.Security is null ? null : securityIds[CompanyMatcher.GetKey(row.Security)],
        Type = row.Type,
        TradeDate = row.TradeDate,
        SettleDate = row.SettleDate,
        Quantity = row.Quantity,
        UnitPrice = row.UnitPrice,
        PriceCurrency = row.PriceCurrency,
        FxRateToGbp = row.FxRateToGbp,
        FeesGbp = row.FeesGbp,
        AmountGbp = row.AmountGbp,
        SourceReference = row.SourceReference,
        RowHash = row.RowHash,
        Note = row.Note,
    };
}
