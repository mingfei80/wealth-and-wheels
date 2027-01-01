using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.JoinCategory;

/// <summary>Moves the payments and shop rules of a category to the one that is kept, and removes it. Everything is saved together, or nothing is.</summary>
public sealed class JoinCategoryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPost("/categories/{id:guid}/join", HandleAsync)
            .WithName("JoinCategory");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, JoinCategoryRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (id == request.IntoCategoryId)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["IntoCategoryId"] = ["Choose another category."] });
        }

        using var turn = await PaymentLock.EnterAsync(cancellationToken);
        var categories = await dbContext.Set<Category>()
            .Where(category => category.Id == id || category.Id == request.IntoCategoryId)
            .ToDictionaryAsync(category => category.Id, cancellationToken);
        if (!categories.TryGetValue(id, out var removed) || !categories.TryGetValue(request.IntoCategoryId, out var kept))
        {
            return TypedResults.NotFound();
        }

        var payments = await dbContext.Set<Payment>().Where(payment => payment.CategoryId == id).ToListAsync(cancellationToken);
        payments.ForEach(payment => payment.CategoryId = kept.Id);

        var rules = await dbContext.Set<ShopRule>().Where(rule => rule.CategoryId == id).ToListAsync(cancellationToken);
        rules.ForEach(rule => rule.CategoryId = kept.Id);

        dbContext.Remove(removed);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
