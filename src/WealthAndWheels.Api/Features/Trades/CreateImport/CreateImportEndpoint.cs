using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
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
        ImportRequest request, ImportPlanner planner, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        ImportPlan? plan;
        try
        {
            plan = await planner.PlanAsync(request, cancellationToken);
        }
        catch (BrokerFileException exception)
        {
            return TradesRules.FileProblem(exception);
        }

        if (plan is null)
        {
            return TypedResults.NotFound();
        }

        var newRows = plan.Files.SelectMany(file => file.Rows).Where(row => row.Status == ImportRowStatus.New).ToList();
        var securities = await GetOrAddSecuritiesAsync(dbContext, request.AccountId, newRows, cancellationToken);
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
                .Select(row => ToEntity(row.Transaction, batch, securities)));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new CreateImportResponse(newRows.Count));
    }

    /// <summary>The ISIN identifies a company exactly, so no confirmation is needed. Also saves what this broker calls it.</summary>
    private static async Task<Dictionary<string, Security>> GetOrAddSecuritiesAsync(
        AppDbContext dbContext, Guid accountId, List<PlannedRow> rows, CancellationToken cancellationToken)
    {
        var fileSecurities = rows.Select(row => row.Transaction.Security).OfType<FileSecurity>().DistinctBy(item => item.Isin).ToList();
        var isins = fileSecurities.Select(item => item.Isin).ToList();
        var securities = await dbContext.Set<Security>()
            .Where(security => isins.Contains(security.Isin))
            .ToDictionaryAsync(security => security.Isin!, cancellationToken);

        var brokerId = await dbContext.Set<Account>()
            .Where(account => account.Id == accountId).Select(account => account.BrokerId).SingleAsync(cancellationToken);
        var aliases = (await dbContext.Set<SecurityAlias>()
            .Where(alias => alias.BrokerId == brokerId).Select(alias => alias.Name).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var item in fileSecurities)
        {
            if (!securities.TryGetValue(item.Isin!, out var security))
            {
                security = new Security { Name = item.Name, Ticker = item.Ticker, Isin = item.Isin, QuoteCurrency = item.QuoteCurrency };
                securities.Add(item.Isin!, security);
                dbContext.Add(security);
            }

            if (aliases.Add(item.Name))
            {
                dbContext.Add(new SecurityAlias { SecurityId = security.Id, BrokerId = brokerId, Name = item.Name });
            }
        }

        return securities;
    }

    private static AccountTransaction ToEntity(FileTransaction row, ImportBatch batch, Dictionary<string, Security> securities) => new()
    {
        AccountId = batch.AccountId,
        ImportBatchId = batch.Id,
        SecurityId = row.Security is null ? null : securities[row.Security.Isin!].Id,
        Type = row.Type,
        TradeDate = row.TradeDate,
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
