using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>
/// Finds the companies in a file. An ISIN identifies one exactly. A name doesn't, so a new name is confirmed by the
/// user once, and then remembered for that broker.
/// </summary>
public sealed class CompanyMatcher(AppDbContext dbContext)
{
    /// <summary>The names the user must confirm before the new rows can be saved.</summary>
    public async Task<List<UnknownCompany>> FindUnknownAsync(Guid accountId, ImportPlan plan, CancellationToken cancellationToken)
    {
        var aliases = await GetAliasesAsync(await GetBrokerIdAsync(accountId, cancellationToken), cancellationToken);
        var names = GetSecurities(plan).Where(item => item.Isin is null && !aliases.ContainsKey(item.Name)).Select(item => item.Name);
        var securities = await dbContext.Set<Security>().AsNoTracking()
            .OrderBy(security => security.Name)
            .Select(security => new CompanySuggestion(security.Id, security.Name))
            .ToListAsync(cancellationToken);
        var byKey = securities.ToLookup(security => CompanyNames.GetKey(security.Name));

        // Names with the same key get the same new name, so they become one company.
        return [.. names
            .GroupBy(CompanyNames.GetKey)
            .SelectMany(group => group.Select(name =>
                new UnknownCompany(name, CompanyNames.Clean(group.First()), byKey[group.Key].FirstOrDefault())))
            .OrderBy(company => company.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The company of each new row, by <see cref="GetKey"/>. Adds new companies and names, without saving.</summary>
    /// <exception cref="BrokerFileException">A new name isn't confirmed, or the company chosen for it isn't found.</exception>
    public async Task<Dictionary<string, Guid>> GetOrAddAsync(ImportRequest request, ImportPlan plan, CancellationToken cancellationToken)
    {
        var brokerId = await GetBrokerIdAsync(request.AccountId, cancellationToken);
        var aliases = await GetAliasesAsync(brokerId, cancellationToken);
        var securities = await dbContext.Set<Security>().ToListAsync(cancellationToken);
        var found = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in GetSecurities(plan))
        {
            var id = item.Isin is null && aliases.TryGetValue(item.Name, out var known)
                ? known
                : GetOrAdd(item, request.Companies, securities).Id;
            found.Add(GetKey(item), id);
            if (aliases.TryAdd(item.Name, id))
            {
                dbContext.Add(new SecurityAlias { SecurityId = id, BrokerId = brokerId, Name = item.Name });
            }
        }

        return found;
    }

    public static string GetKey(FileSecurity security) => security.Isin ?? security.Name;

    private Security GetOrAdd(FileSecurity item, IReadOnlyList<CompanyChoice>? choices, List<Security> securities)
    {
        var added = new Security { Name = item.Name, Ticker = item.Ticker, Isin = item.Isin, QuoteCurrency = item.QuoteCurrency };
        Security? existing;
        if (item.Isin is not null)
        {
            existing = securities.Find(security => security.Isin == item.Isin);
        }
        else
        {
            var choice = choices?.FirstOrDefault(choice => string.Equals(choice.Name, item.Name, StringComparison.OrdinalIgnoreCase))
                ?? throw new BrokerFileException($"Confirm which company \"{item.Name}\" is.");
            if (choice.SecurityId is { } id)
            {
                return securities.Find(security => security.Id == id)
                    ?? throw new BrokerFileException($"The company chosen for \"{item.Name}\" isn't found.");
            }

            added.Name = choice.NewName!.Trim();
            added.QuoteCurrency = choice.QuoteCurrency!;
            existing = securities.Find(security => string.Equals(security.Name, added.Name, StringComparison.OrdinalIgnoreCase));
        }

        if (existing is not null)
        {
            return existing;
        }

        dbContext.Add(added);
        securities.Add(added);
        return added;
    }

    private static IEnumerable<FileSecurity> GetSecurities(ImportPlan plan) => plan.Files
        .SelectMany(file => file.Rows)
        .Where(row => row.Status == ImportRowStatus.New)
        .Select(row => row.Transaction.Security)
        .OfType<FileSecurity>()
        .DistinctBy(GetKey, StringComparer.OrdinalIgnoreCase);

    private async Task<Guid> GetBrokerIdAsync(Guid accountId, CancellationToken cancellationToken) =>
        await dbContext.Set<Account>()
            .Where(account => account.Id == accountId).Select(account => account.BrokerId).SingleAsync(cancellationToken);

    private async Task<Dictionary<string, Guid>> GetAliasesAsync(Guid brokerId, CancellationToken cancellationToken) =>
        new(
            await dbContext.Set<SecurityAlias>()
                .Where(alias => alias.BrokerId == brokerId)
                .ToDictionaryAsync(alias => alias.Name, alias => alias.SecurityId, cancellationToken),
            StringComparer.OrdinalIgnoreCase);
}

/// <summary>A name this broker hasn't used before.</summary>
public sealed record UnknownCompany(string Name, string SuggestedNewName, CompanySuggestion? Suggestion);

public sealed record CompanySuggestion(Guid Id, string Name);
