using System.Linq.Expressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetPayments;

/// <summary>
/// Lists payments, with their totals. Sorts by <c>paymentDate</c> (the default), <c>accountName</c>,
/// <c>description</c>, <c>sourceCategory</c>, <c>amountGbp</c>, <c>shopName</c>, <c>type</c> or <c>categoryName</c>.
/// </summary>
public sealed class GetPaymentsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapExpensesGroup()
            .MapGet("/payments", HandleAsync)
            .WithName("GetPayments")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<PaymentPageResponse>> HandleAsync(
        [AsParameters] PagedRequest request,
        [AsParameters] PaymentFilter filter,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var search = filter.Search?.Trim() ?? string.Empty;
        var payments = dbContext.Set<Payment>().AsNoTracking().Where(payment =>
            (filter.SpendingAccountId == null || payment.SpendingAccountId == filter.SpendingAccountId)
            && (search == string.Empty || payment.Description.Contains(search) || payment.ShopName!.Contains(search)
                || payment.Note!.Contains(search))
            && (filter.FromDate == null || payment.PaymentDate >= filter.FromDate)
            && (filter.ToDate == null || payment.PaymentDate <= filter.ToDate)
            && (filter.Type == null || payment.Type == filter.Type)
            && (filter.CategoryId == null || payment.CategoryId == filter.CategoryId)
            && (!filter.IsToSort || (payment.Type == PaymentType.Spending && payment.CategoryId == null)));

        // The id comes last, so rows with equal values keep one order across pages.
        var items = await Sort(payments, request)
            .ThenByDescending(payment => payment.PaymentDate)
            .ThenBy(payment => payment.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(payment => new PaymentResponse(
                payment.Id,
                payment.SpendingAccountId,
                payment.SpendingAccount.Name,
                payment.PaymentDate,
                payment.Description,
                payment.AmountGbp,
                payment.SourceCategory,
                payment.ShopName,
                payment.Type,
                payment.CategoryId,
                payment.Category!.Name,
                payment.IsSetByHand,
                payment.Note))
            .ToListAsync(cancellationToken);

        // Null when no payment matches.
        var totals = await payments
            .GroupBy(_ => 1)
            .Select(all => new
            {
                Count = all.Count(),
                MoneyOut = all.Sum(payment => payment.AmountGbp > 0 ? payment.AmountGbp : 0),
                MoneyIn = all.Sum(payment => payment.AmountGbp < 0 ? -payment.AmountGbp : 0),
            })
            .SingleOrDefaultAsync(cancellationToken);

        var page = new PagedList<PaymentResponse>(items, request.Page, request.PageSize, totals?.Count ?? 0);
        return TypedResults.Ok(new PaymentPageResponse(page, totals?.MoneyOut ?? 0, totals?.MoneyIn ?? 0));
    }

    private static IOrderedQueryable<Payment> Sort(IQueryable<Payment> payments, PagedRequest request)
    {
        return request.SortBy?.ToUpperInvariant() switch
        {
            "ACCOUNTNAME" => By(payment => payment.SpendingAccount.Name),
            "DESCRIPTION" => By(payment => payment.Description),
            "SOURCECATEGORY" => By(payment => payment.SourceCategory),
            "AMOUNTGBP" => By(payment => payment.AmountGbp),
            "SHOPNAME" => By(payment => payment.ShopName ?? payment.Description),
            "TYPE" => By(payment => payment.Type),
            "CATEGORYNAME" => By(payment => payment.Category!.Name),
            _ => By(payment => payment.PaymentDate),
        };

        IOrderedQueryable<Payment> By<TKey>(Expression<Func<Payment, TKey>> key) =>
            request.SortDirection == SortDirection.Desc ? payments.OrderByDescending(key) : payments.OrderBy(key);
    }
}
