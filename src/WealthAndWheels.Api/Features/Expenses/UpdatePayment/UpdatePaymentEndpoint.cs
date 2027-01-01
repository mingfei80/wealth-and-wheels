using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.UpdatePayment;

/// <summary>
/// Sets the shop, type and category of one payment by hand, or gives them back to the shop rules. Also saves its note.
/// What the statement says, such as the date and the amount, can't be changed.
/// </summary>
public sealed class UpdatePaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapPut("/payments/{id:guid}", HandleAsync)
            .WithName("UpdatePayment")
            .WithValidation<UpdatePaymentRequest>();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid id, UpdatePaymentRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        using var turn = await PaymentLock.EnterAsync(cancellationToken);
        var payment = await dbContext.Set<Payment>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (payment is null || (request is { IsSetByHand: true, CategoryId: { } categoryId }
            && !await dbContext.Set<Category>().AnyAsync(category => category.Id == categoryId, cancellationToken)))
        {
            return TypedResults.NotFound();
        }

        (payment.IsSetByHand, payment.Note) = (request.IsSetByHand, TrimToNull(request.Note));
        (payment.ShopName, payment.Type, payment.CategoryId) = (TrimToNull(request.ShopName), request.Type, request.CategoryId);

        // The rules leave a payment alone that is set by hand. Otherwise they replace the three values above.
        new ShopRuleMatcher(await dbContext.Set<ShopRule>().ToListAsync(cancellationToken)).Sort(payment);

        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static string? TrimToNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
