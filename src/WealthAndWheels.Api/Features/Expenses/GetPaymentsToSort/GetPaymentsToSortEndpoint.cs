using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.GetPaymentsToSort;

/// <summary>
/// Lists the spending without a category, by shop. Sorts by <c>matchText</c> (the default), <c>latestDate</c>,
/// <c>paymentCount</c>, <c>amountGbp</c> or <c>suggestedCategoryName</c>. Saving a shop rule sorts a shop.
/// </summary>
public sealed class GetPaymentsToSortEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapGet("/payments/to-sort", HandleAsync)
            .WithName("GetPaymentsToSort")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PaymentsToSortResponse>> HandleAsync(
        [AsParameters] PagedRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var payments = await dbContext.Set<Payment>().AsNoTracking()
            .Where(payment => payment.Type == PaymentType.Spending && payment.CategoryId == null)
            .OrderByDescending(payment => payment.PaymentDate).ThenBy(payment => payment.Id)
            .ToListAsync(cancellationToken);
        var suggestions = await GetSuggestionsAsync(dbContext, cancellationToken);

        var shops = ShopGrouper.Group(payments).Select(group =>
        {
            var latest = group.Payments.MaxBy(payment => payment.PaymentDate)!;
            var (categoryId, categoryName) = group.Payments
                .Select(payment => suggestions.GetValueOrDefault(payment.SourceCategory ?? ""))
                .FirstOrDefault(category => category.Id is not null);
            return new ShopToSortResponse(
                group.MatchText, latest.Description, latest.PaymentDate, group.Payments.Count,
                group.Payments.Sum(payment => payment.AmountGbp), categoryId, categoryName);
        }).ToList();

        Func<ShopToSortResponse, object?> sortBy = request.SortBy?.ToUpperInvariant() switch
        {
            "LATESTDATE" => shop => shop.LatestDate,
            "PAYMENTCOUNT" => shop => shop.PaymentCount,
            "AMOUNTGBP" => shop => shop.AmountGbp,
            "SUGGESTEDCATEGORYNAME" => shop => shop.SuggestedCategoryName,
            _ => shop => shop.MatchText,
        };
        var sorted = request.SortDirection == SortDirection.Desc ? shops.OrderByDescending(sortBy) : shops.OrderBy(sortBy);
        var page = sorted.ThenBy(shop => shop.MatchText).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize);
        return TypedResults.Ok(new PaymentsToSortResponse(
            new PagedList<ShopToSortResponse>([.. page], request.Page, request.PageSize, shops.Count),
            payments.Count, payments.Sum(payment => payment.AmountGbp)));
    }

    /// <summary>
    /// The user's category for a category in the files. Only if at least 3 of 4 shops with that category in the file
    /// have the same one, and at least 2 shops: no suggestion is better than a wrong one.
    /// </summary>
    private static async Task<Dictionary<string, (Guid? Id, string? Name)>> GetSuggestionsAsync(
        AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var shops = await dbContext.Set<Payment>()
            .Where(payment => payment.SourceCategory != null && payment.CategoryId != null)
            .Select(payment => new
            {
                payment.SourceCategory,
                payment.CategoryId,
                CategoryName = payment.Category!.Name,
                Shop = payment.ShopName ?? payment.Description,
            })
            .Distinct()
            .ToListAsync(cancellationToken);

        return shops.GroupBy(shop => shop.SourceCategory!)
            .Select(source => (
                Source: source.Key,
                ShopCount: source.Count(),
                Best: source.GroupBy(shop => (shop.CategoryId, shop.CategoryName)).MaxBy(category => category.Count())!))
            .Where(item => item.Best.Count() >= 2 && item.Best.Count() * 4 >= item.ShopCount * 3)
            .ToDictionary(item => item.Source, item => ((Guid?)item.Best.Key.CategoryId, (string?)item.Best.Key.CategoryName));
    }
}
