using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.DeleteShopRule;

/// <summary>Deletes a shop rule. Its payments go to the next rule that fits, or back to "to sort".</summary>
public sealed class DeleteShopRuleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapDelete("/shop-rules/{id:guid}", HandleAsync)
            .WithName("DeleteShopRule");

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        Guid id, AppDbContext dbContext, PaymentSorter sorter, CancellationToken cancellationToken)
    {
        using var turn = await PaymentLock.EnterAsync(cancellationToken);
        var rule = await dbContext.Set<ShopRule>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (rule is null)
        {
            return TypedResults.NotFound();
        }

        dbContext.Remove(rule);
        await sorter.SaveAndSortAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
