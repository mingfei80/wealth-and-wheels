using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.PreviewShopRules;

/// <summary>Shows what loading a file with shop rules would do. Saves nothing.</summary>
public sealed class PreviewShopRulesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/shop-rules/file/preview", HandleAsync)
            .WithName("PreviewShopRules")
            .WithValidation<ShopRuleFileRequest>();

    private static async Task<Results<Ok<List<ShopRulePreviewRow>>, ValidationProblem>> HandleAsync(
        ShopRuleFileRequest request, ShopRuleFilePlanner planner, CancellationToken cancellationToken)
    {
        try
        {
            return TypedResults.Ok((await planner.PlanAsync(request.File, cancellationToken)).ConvertAll(item => new ShopRulePreviewRow(
                item.Row.LineNumber, item.Status, item.Message, item.Row.MatchText, item.Row.ShopName, item.Row.Type, item.Row.CategoryName)));
        }
        catch (ImportFileException exception)
        {
            return ExpensesRules.FileProblem(exception);
        }
    }
}
