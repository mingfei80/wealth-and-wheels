using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.JoinSecurity;

/// <summary>
/// Joins two companies that are really one. The transactions, names, events, reminders and sell plans move to the company that is kept,
/// and the other one is removed. Everything is saved together, or nothing is.
/// </summary>
public sealed class JoinSecurityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/securities/{id:guid}/join", HandleAsync)
            .WithName("JoinSecurity");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, JoinSecurityRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (id == request.IntoSecurityId)
        {
            return TradesRules.NameProblem("Choose another company.");
        }

        var securities = await dbContext.Set<Security>()
            .Include(security => security.Aliases)
            .Where(security => security.Id == id || security.Id == request.IntoSecurityId)
            .ToDictionaryAsync(security => security.Id, cancellationToken);
        if (!securities.TryGetValue(id, out var removed) || !securities.TryGetValue(request.IntoSecurityId, out var kept))
        {
            return TypedResults.NotFound();
        }

        if (removed.Isin is not null && kept.Isin is not null && removed.Isin != kept.Isin)
        {
            return TradesRules.NameProblem("These have different ISINs, so they are different companies or share classes.");
        }

        var events = await dbContext.Set<CompanyEvent>()
            .Where(item => item.SecurityId == id || item.NewSecurityId == id || item.SecurityId == kept.Id)
            .ToListAsync(cancellationToken);
        foreach (var item in events)
        {
            item.SecurityId = item.SecurityId == id ? kept.Id : item.SecurityId;
            item.NewSecurityId = item.NewSecurityId == id ? kept.Id : item.NewSecurityId;
        }

        if (events.Exists(item => item.SecurityId == item.NewSecurityId))
        {
            return TradesRules.NameProblem("A merger between these is recorded, so they are different companies.");
        }

        // The same split on both would count twice after joining. Buyouts can't repeat: each has its own payment.
        if (events.Where(item => item.SecurityId == kept.Id && item.Type != CompanyEventType.Buyout)
            .GroupBy(item => (item.Type, item.EffectiveDate)).Any(group => group.Count() > 1))
        {
            return TradesRules.NameProblem("Both have the same company event. Delete one of the two first.");
        }

        var transactions = await dbContext.Set<AccountTransaction>()
            .Where(transaction => transaction.SecurityId == id).ToListAsync(cancellationToken);
        transactions.ForEach(transaction => transaction.SecurityId = kept.Id);

        var reminders = await dbContext.Set<Reminder>().Where(item => item.SecurityId == id).ToListAsync(cancellationToken);
        reminders.ForEach(reminder => reminder.SecurityId = kept.Id);

        var names = removed.Aliases.ToList();
        names.ForEach(alias => alias.SecurityId = kept.Id);
        if (!names.Concat(kept.Aliases).Select(alias => alias.Name).Append(kept.Name).Contains(removed.Name, StringComparer.OrdinalIgnoreCase))
        {
            dbContext.Add(new SecurityAlias { SecurityId = kept.Id, Name = removed.Name });
        }

        // One price for the company, and one plan in each account. Those of the kept company win.
        var prices = await dbContext.Set<SecurityPrice>()
            .Where(price => price.SecurityId == id || price.SecurityId == kept.Id).ToListAsync(cancellationToken);
        var plans = await dbContext.Set<SellPlan>()
            .Where(plan => plan.SecurityId == id || plan.SecurityId == kept.Id).ToListAsync(cancellationToken);
        var extraPrices = prices.Where(price => price.SecurityId == id && prices.Count > 1).ToList();
        var extraPlans = plans.Where(plan => plan.SecurityId == id && plans.Count(other => other.AccountId == plan.AccountId) > 1).ToList();
        dbContext.RemoveRange([.. extraPrices, .. extraPlans]);
        prices.Except(extraPrices).ToList().ForEach(price => price.SecurityId = kept.Id);
        plans.Except(extraPlans).ToList().ForEach(plan => plan.SecurityId = kept.Id);

        kept.Isin ??= removed.Isin;
        kept.Ticker ??= removed.Ticker;
        kept.DelistedDate ??= removed.DelistedDate;
        dbContext.Remove(removed);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
