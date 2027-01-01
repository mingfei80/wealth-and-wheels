using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.LoadShopRules;

/// <summary>Adds and changes the shop rules in a file, and sorts the saved payments again. Rules that aren't in the file stay.</summary>
public sealed class LoadShopRulesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/shop-rules/file", HandleAsync)
            .WithName("LoadShopRules")
            .WithValidation<ShopRuleFileRequest>();

    private static async Task<Results<Ok<LoadShopRulesResponse>, ValidationProblem>> HandleAsync(
        ShopRuleFileRequest request, ShopRuleFilePlanner planner, PaymentSorter sorter, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        using var turn = await PaymentLock.EnterAsync(cancellationToken);
        try
        {
            var plan = await planner.PlanAsync(request.File, cancellationToken);
            foreach (var item in plan.Where(item => item.Status is ShopRuleRowStatus.New or ShopRuleRowStatus.Changed))
            {
                item.Request!.CopyTo(item.Rule ?? dbContext.Add(new ShopRule { MatchText = item.Request.MatchText }).Entity);
            }

            await sorter.SaveAndSortAsync(cancellationToken);
            return TypedResults.Ok(new LoadShopRulesResponse(
                plan.Count(item => item.Status == ShopRuleRowStatus.New), plan.Count(item => item.Status == ShopRuleRowStatus.Changed)));
        }
        catch (ImportFileException exception)
        {
            return ExpensesRules.FileProblem(exception);
        }
    }
}
