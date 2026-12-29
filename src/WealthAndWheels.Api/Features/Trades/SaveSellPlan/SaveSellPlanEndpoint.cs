using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.SaveSellPlan;

/// <summary>Saves the price at which the user would sell a holding, or removes it.</summary>
public sealed class SaveSellPlanEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/sell-plans", HandleAsync)
            .WithName("SaveSellPlan")
            .WithValidation<SaveSellPlanRequest>();

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        SaveSellPlanRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!await dbContext.Set<Account>().AnyAsync(item => item.Id == request.AccountId, cancellationToken)
            || !await dbContext.Set<Security>().AnyAsync(item => item.Id == request.SecurityId, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var plan = await dbContext.Set<SellPlan>().SingleOrDefaultAsync(
            item => item.AccountId == request.AccountId && item.SecurityId == request.SecurityId, cancellationToken);
        if (request.TargetPrice is not { } targetPrice)
        {
            dbContext.RemoveRange(new[] { plan }.OfType<SellPlan>());
        }
        else
        {
            if (plan is null)
            {
                plan = new SellPlan { AccountId = request.AccountId, SecurityId = request.SecurityId, Currency = request.Currency };
                dbContext.Add(plan);
            }

            (plan.TargetPrice, plan.Currency) = (targetPrice, request.Currency);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}

/// <summary>Without a target price, the plan is removed.</summary>
public sealed record SaveSellPlanRequest(Guid AccountId, Guid SecurityId, string Currency, decimal? TargetPrice = null);
