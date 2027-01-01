using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>
/// Finds the companies in a file. A saved ISIN identifies one exactly. A name doesn't, so a new name is confirmed by
/// the user once, and then remembered for that broker.
/// </summary>
public sealed class CompanyMatcher(AppDbContext dbContext)
{
    /// <summary>The names the user must confirm before the new rows can be saved.</summary>
    public async Task<List<UnknownCompany>> FindUnknownAsync(Guid accountId, ImportPlan plan, CancellationToken cancellationToken)
    {
        var aliases = await GetAliasesAsync(await GetBrokerIdAsync(accountId, cancellationToken), cancellationToken);
        var securities = await dbContext.Set<Security>().AsNoTracking()
            .OrderBy(security => security.Name)
            .ToListAsync(cancellationToken);
        var otherNames = await dbContext.Set<SecurityAlias>().AsNoTracking()
            .Select(alias => new { alias.SecurityId, alias.Name })
            .ToListAsync(cancellationToken);

        // A company's own name comes first. Its old names, and its names at other brokers, are good suggestions too.
        var byKey = securities.Select(security => (security.Name, Security: security))
            .Concat(otherNames.Join(securities, name => name.SecurityId, security => security.Id, (name, security) => (name.Name, Security: security)))
            .ToLookup(item => CompanyNames.GetKey(item.Name), item => item.Security);
        var unknown = GetSecurities(plan).Where(item => item.Isin is null
            ? !aliases.ContainsKey(item.Name)
            : FindSameName(item, securities) is not null);

        // Names with the same key get the same new name, so they become one company.
        return [.. unknown
            .GroupBy(item => CompanyNames.GetKey(item.Name))
            .SelectMany(group => group.Select(item => new UnknownCompany(
                item.Name,
                CompanyNames.Clean(group.First().Name),
                item.QuoteCurrency,
                byKey[group.Key].Where(security => item.Isin is null || security.Isin is null)
                    .Select(security => new CompanySuggestion(security.Id, security.Name)).FirstOrDefault())))
            .OrderBy(company => company.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The company of each new row, by <see cref="GetKey"/>. Adds new companies and names, without saving.</summary>
    /// <exception cref="ImportFileException">A new name isn't confirmed, or the company chosen for it isn't found.</exception>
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

    /// <summary>
    /// A company saved by name only, that may be the one with this new ISIN. Without asking, it would be added twice.
    /// </summary>
    private static Security? FindSameName(FileSecurity item, List<Security> securities) =>
        securities.Exists(security => security.Isin == item.Isin)
            ? null
            : securities.Find(security => security.Isin is null && CompanyNames.GetKey(security.Name) == CompanyNames.GetKey(item.Name));

    private Security GetOrAdd(FileSecurity item, IReadOnlyList<CompanyChoice>? choices, List<Security> securities)
    {
        if (item.Isin is not null && securities.Find(security => security.Isin == item.Isin) is { } sameIsin)
        {
            return sameIsin;
        }

        var added = new Security { Name = item.Name, Ticker = item.Ticker, Isin = item.Isin, QuoteCurrency = item.QuoteCurrency };
        if (item.Isin is null || FindSameName(item, securities) is not null)
        {
            var choice = choices?.FirstOrDefault(choice => string.Equals(choice.Name, item.Name, StringComparison.OrdinalIgnoreCase))
                ?? throw new ImportFileException($"Confirm which company \"{item.Name}\" is.");
            added.Name = choice.NewName?.Trim() ?? "";
            added.QuoteCurrency = choice.QuoteCurrency ?? "";
            var chosen = securities.Find(security => choice.SecurityId is { } id
                ? security.Id == id
                : string.Equals(security.Name, added.Name, StringComparison.OrdinalIgnoreCase));
            if (chosen is null && choice.SecurityId is not null)
            {
                throw new ImportFileException($"The company chosen for \"{item.Name}\" isn't found.");
            }

            if (chosen is not null)
            {
                return AddIsin(chosen, item);
            }
        }

        dbContext.Add(added);
        securities.Add(added);
        return added;
    }

    /// <summary>From now on, the ISIN finds this company without asking.</summary>
    private static Security AddIsin(Security security, FileSecurity item)
    {
        if (item.Isin is not null && security.Isin is not null)
        {
            throw new ImportFileException($"\"{security.Name}\" has another ISIN than \"{item.Name}\", so they are different companies.");
        }

        security.Isin ??= item.Isin;
        security.Ticker ??= item.Ticker;
        return security;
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
public sealed record UnknownCompany(string Name, string SuggestedNewName, string QuoteCurrency, CompanySuggestion? Suggestion);

public sealed record CompanySuggestion(Guid Id, string Name);
