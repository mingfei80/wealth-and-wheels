using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetCurrent;

namespace WealthAndWheels.Api.Features.Trades.GetReminders;

/// <summary>Lists what is still to do, the earliest date first, or what is done, the latest date first. Those without a date come last.</summary>
public sealed class GetRemindersEndpoint : IEndpoint
{
    private const int SoonDays = 7;

    /// <summary>A date ends at midnight in the UK, not at midnight UTC.</summary>
    private static readonly TimeZoneInfo _london = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapGet("/reminders", HandleAsync)
            .WithName("GetReminders")
            .WithValidation<PagedRequest>();

    private static async Task<Ok<RemindersResponse>> HandleAsync(
        [AsParameters] PagedRequest request,
        AppDbContext dbContext,
        CurrentReader currentReader,
        CancellationToken cancellationToken,
        bool isDone = false,
        bool includePrices = false)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _london).DateTime);
        var reminders = dbContext.Set<Reminder>().AsNoTracking().Where(item => item.DoneAt != null == isDone);
        var sorted = isDone
            ? reminders.OrderByDescending(item => item.DueDate).ThenByDescending(item => item.DoneAt)
            : reminders.OrderBy(item => item.DueDate == null).ThenBy(item => item.DueDate);
        var items = await sorted.ThenBy(item => item.Security!.Name).ThenBy(item => item.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(item => new ReminderResponse(
                item.Id,
                item.SecurityId,
                item.Security!.Name,
                item.Text,
                item.DueDate,
                item.IsDateGuess,
                item.Plan,
                item.Comment,
                isDone ? ReminderStatus.Done : GetStatus(item.DueDate, today)))
            .ToListAsync(cancellationToken);

        if (includePrices)
        {
            var prices = await GetPricesAsync(currentReader, cancellationToken);
            items = [.. items.Select(item => item with { Prices = item.SecurityId is { } id ? prices.GetValueOrDefault(id) : null })];
        }

        var totalCount = await reminders.CountAsync(cancellationToken);
        var lastSoonDate = today.AddDays(SoonDays);
        var dueCount = await dbContext.Set<Reminder>().CountAsync(item => item.DoneAt == null && item.DueDate <= lastSoonDate, cancellationToken);
        return TypedResults.Ok(new RemindersResponse(
            new PagedList<ReminderResponse>(items, request.Page, request.PageSize, totalCount), dueCount));
    }

    /// <summary>The same figures as the share currency view of Current.</summary>
    private static async Task<Dictionary<Guid, SharePricesResponse>> GetPricesAsync(CurrentReader currentReader, CancellationToken cancellationToken)
    {
        var (holdings, grouper) = await currentReader.GetAsync(cancellationToken);
        return grouper.Group(holdings.Where(item => item.Quantity > 0), CurrentGrouping.Company).ToDictionary(
            company => company.Holdings[0].SecurityId,
            company =>
            {
                var (currency, cost) = (company.ShareFigures!.Currency, company.ShareFigures.Cost);
                var average = cost?.Amount / company.Holdings.Sum(holding => holding.Quantity);
                var price = company.Holdings[0].Price;
                // A share that costs less than 1 needs more decimals.
                return new SharePricesResponse(
                    currency,
                    price?.Price,
                    price?.IsOld ?? false,
                    average is { } amount ? Math.Round(amount, amount < 1 ? 4 : 2) : null,
                    cost?.IsEstimated ?? false,
                    company.ShareFigures.Percent);
            });
    }

    private static ReminderStatus GetStatus(DateOnly? dueDate, DateOnly today) =>
        dueDate is not { } date ? ReminderStatus.NoDate
        : date < today ? ReminderStatus.Overdue
        : date <= today.AddDays(SoonDays) ? ReminderStatus.DueSoon
        : ReminderStatus.Later;
}
