using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.Features.Expenses.GetShopRules;

/// <summary>
/// Lists the shop rules. Sorts by <c>matchText</c> (the default), <c>shopName</c>, <c>type</c>, <c>categoryName</c> or
/// <c>paymentCount</c>. The search looks in the text, the shop name and the category name.
/// </summary>
public sealed class GetShopRulesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapGet("/shop-rules", HandleAsync)
            .WithName("GetShopRules")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PagedList<ShopRuleResponse>>> HandleAsync(
        [AsParameters] PagedRequest request, string? search, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var rules = await dbContext.Set<ShopRule>().AsNoTracking().ToListAsync(cancellationToken);
        var categories = await dbContext.Set<Category>()
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);
        var descriptions = await dbContext.Set<Payment>().Where(payment => !payment.IsSetByHand)
            .Select(payment => payment.Description).ToListAsync(cancellationToken);

        // The database can't tell which rule wins. So the counts are made here, and the list with them.
        var matcher = new ShopRuleMatcher(rules);
        var counts = descriptions.CountBy(description => matcher.Find(description)?.Id ?? Guid.Empty).ToDictionary();
        var found = rules
            .Select(rule => new ShopRuleResponse(
                rule.Id, rule.MatchText, rule.ShopName, rule.Type, rule.CategoryId,
                categories.GetValueOrDefault(rule.CategoryId ?? Guid.Empty), counts.GetValueOrDefault(rule.Id)))
            .Where(rule => new[] { rule.MatchText, rule.ShopName, rule.CategoryName }
                .Any(text => text?.Contains(search?.Trim() ?? "", StringComparison.OrdinalIgnoreCase) == true))
            .ToList();

        Func<ShopRuleResponse, object?> sortBy = request.SortBy?.ToUpperInvariant() switch
        {
            "SHOPNAME" => rule => rule.ShopName,
            "TYPE" => rule => rule.Type,
            "CATEGORYNAME" => rule => rule.CategoryName,
            "PAYMENTCOUNT" => rule => rule.PaymentCount,
            _ => rule => rule.MatchText,
        };
        var sorted = request.SortDirection == SortDirection.Desc ? found.OrderByDescending(sortBy) : found.OrderBy(sortBy);
        var page = sorted.ThenBy(rule => rule.MatchText).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize);
        return TypedResults.Ok(new PagedList<ShopRuleResponse>([.. page], request.Page, request.PageSize, found.Count));
    }
}
