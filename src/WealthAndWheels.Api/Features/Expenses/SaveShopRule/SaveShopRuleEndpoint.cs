using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.SaveShopRule;

/// <summary>Adds a shop rule, or changes one, and sorts the saved payments again.</summary>
public sealed class SaveShopRuleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPut("/shop-rules", HandleAsync)
            .WithName("SaveShopRule")
            .WithValidation<SaveShopRuleRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        SaveShopRuleRequest request, AppDbContext dbContext, PaymentSorter sorter, CancellationToken cancellationToken)
    {
        using var turn = await PaymentLock.EnterAsync(cancellationToken);
        var text = ExpensesRules.UseSingleSpaces(request.MatchText);
        var rule = request.Id is { } id
            ? await dbContext.Set<ShopRule>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            : dbContext.Add(new ShopRule { MatchText = text }).Entity;
        if (rule is null || (request.CategoryId is { } categoryId
            && !await dbContext.Set<Category>().AnyAsync(category => category.Id == categoryId, cancellationToken)))
        {
            return TypedResults.NotFound();
        }

        if (await dbContext.Set<ShopRule>().AnyAsync(other => other.MatchText == text && other.Id != rule.Id, cancellationToken))
        {
            return ExpensesRules.NameInUse(text, nameof(request.MatchText));
        }

        (rule.MatchText, rule.Type, rule.CategoryId) = (text, request.Type, request.CategoryId);
        rule.ShopName = string.IsNullOrWhiteSpace(request.ShopName) ? null : request.ShopName.Trim();
        await sorter.SaveAndSortAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
