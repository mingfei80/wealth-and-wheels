using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Reads files and compares them with what is saved. Used by both the preview and the import. Saves nothing.</summary>
public sealed class ImportPlanner(AppDbContext dbContext, IEnumerable<IBrokerFileReader> readers)
{
    /// <returns>The plan, or null when the account isn't found.</returns>
    /// <exception cref="ImportFileException">A file can't be read.</exception>
    public async Task<ImportPlan?> PlanAsync(ImportRequest request, CancellationToken cancellationToken)
    {
        var account = await dbContext.Set<Account>()
            .Where(account => account.Id == request.AccountId)
            .Join(dbContext.Set<Broker>(), account => account.BrokerId, broker => broker.Id, (account, broker) => new { broker.Code, account.AccountType })
            .SingleOrDefaultAsync(cancellationToken);
        if (account is null)
        {
            return null;
        }

        var reader = readers.SingleOrDefault(item => item.BrokerCode == account.Code)
            ?? throw new ImportFileException($"Files from {account.Code} can't be imported yet.");
        var files = request.Files
            .Select(file => (file.Name, Hash: Convert.ToHexString(SHA256.HashData(file.Content)), Content: Read(reader, file)))
            .OrderBy(file => file.Content.PeriodStartDate)
            .ToList();
        if (files.Find(file => file.Content.AccountType is { } type && type != account.AccountType) is { Content: not null } wrong)
        {
            throw new ImportFileException(
                $"{wrong.Name}: This file is from another type of account. Check that you picked the right one.");
        }

        var rows = files.SelectMany(file => file.Content.Transactions).ToList();
        var savedByReference = await GetSavedByReferenceAsync(rows, cancellationToken);
        var repeats = new RepeatCounter(await GetSavedHashesAsync(request.AccountId, rows, cancellationToken));

        var planned = new List<PlannedFile>();
        foreach (var (name, hash, content) in files)
        {
            var plannedRows = content.Transactions
                .Select(row => row.SourceReference is null
                    ? new PlannedRow(row, repeats.IsAlreadySaved(row.RowHash!) ? ImportRowStatus.AlreadySaved : ImportRowStatus.New)
                    : PlanByReference(row, request.AccountId, savedByReference))
                .ToList();
            planned.Add(new PlannedFile(name, hash, content, plannedRows));
            repeats.EndFile();
        }

        var contents = files.ConvertAll(file => file.Content);
        var periods = (await dbContext.Set<ImportBatch>()
            .Where(batch => batch.AccountId == request.AccountId)
            .Select(batch => new Period(batch.FileKind, batch.PeriodStartDate, batch.PeriodEndDate))
            .ToListAsync(cancellationToken))
            .Concat(contents.Select(file => new Period(file.Kind, file.PeriodStartDate, file.PeriodEndDate)))
            .ToList();
        var gaps = periods.GroupBy(period => period.Kind)
            .SelectMany(kind => ImportGap.Find(kind.Select(period => (period.StartDate, period.EndDate))))
            .ToList();
        return new ImportPlan(planned, gaps, FindMissingFiles(contents, periods));
    }

    private static BrokerFile Read(IBrokerFileReader reader, ImportFile file)
    {
        try
        {
            return reader.Read(file.Name, file.Content);
        }
        catch (ImportFileException exception)
        {
            throw new ImportFileException($"{file.Name}: {exception.Message}");
        }
    }

    private static PlannedRow PlanByReference(FileTransaction row, Guid accountId, Dictionary<string, SavedRow> saved)
    {
        var current = new SavedRow(accountId, row.Type, row.TradeDate, row.Quantity, row.AmountGbp);
        if (saved.TryAdd(row.SourceReference!, current))
        {
            return new PlannedRow(row, ImportRowStatus.New);
        }

        var existing = saved[row.SourceReference!];
        if (existing == current)
        {
            return new PlannedRow(row, ImportRowStatus.AlreadySaved);
        }

        return new PlannedRow(row, ImportRowStatus.Problem, existing.AccountId == accountId
            ? "Already saved with different values. The saved one is kept."
            : "Already saved in another account. Check that you picked the right one.");
    }

    private async Task<Dictionary<string, SavedRow>> GetSavedByReferenceAsync(List<FileTransaction> rows, CancellationToken cancellationToken)
    {
        var references = rows.Select(row => row.SourceReference).OfType<string>().Distinct().ToList();
        var saved = await dbContext.Set<AccountTransaction>()
            .Where(transaction => references.Contains(transaction.SourceReference!))
            .Select(transaction => new
            {
                transaction.SourceReference,
                Row = new SavedRow(
                    transaction.AccountId, transaction.Type, transaction.TradeDate, transaction.Quantity, transaction.AmountGbp),
            })
            .ToListAsync(cancellationToken);
        return saved.DistinctBy(item => item.SourceReference).ToDictionary(item => item.SourceReference!, item => item.Row);
    }

    private async Task<Dictionary<string, int>> GetSavedHashesAsync(
        Guid accountId, List<FileTransaction> rows, CancellationToken cancellationToken)
    {
        var hashes = rows.Select(row => row.RowHash).OfType<string>().Distinct().ToList();
        return await dbContext.Set<AccountTransaction>()
            .Where(transaction => transaction.AccountId == accountId && hashes.Contains(transaction.RowHash!))
            .GroupBy(transaction => transaction.RowHash!)
            .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
    }

    /// <summary>These payments are in both kinds of file, so their dates must be covered by both.</summary>
    private static List<MissingFile> FindMissingFiles(List<BrokerFile> files, List<Period> periods) =>
        [.. files
            .Select(file => (Other: GetOtherKind(file.Kind), file.TransferDates))
            .SelectMany(file => file.TransferDates
                .Where(date => !periods.Exists(period => period.Kind == file.Other && period.StartDate <= date && date <= period.EndDate))
                .Select(date => (file.Other, Date: date)))
            .GroupBy(missing => missing.Other, missing => missing.Date)
            .Select(group => new MissingFile(group.Key, group.Min(), group.Max()))];

    private static FileKind GetOtherKind(FileKind kind) => kind switch
    {
        FileKind.Capital => FileKind.Income,
        FileKind.Income => FileKind.Capital,
        FileKind.Trades => FileKind.Cash,
        FileKind.Cash => FileKind.Trades,
        _ => kind,
    };

    private sealed record Period(FileKind Kind, DateOnly StartDate, DateOnly EndDate);

    private sealed record SavedRow(Guid AccountId, TransactionType Type, DateOnly TradeDate, decimal? Quantity, decimal AmountGbp);
}
