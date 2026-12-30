using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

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
        [AsParameters] PagedRequest request, AppDbContext dbContext, CancellationToken cancellationToken, bool isDone = false)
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

        var totalCount = await reminders.CountAsync(cancellationToken);
        var lastSoonDate = today.AddDays(SoonDays);
        var dueCount = await dbContext.Set<Reminder>().CountAsync(item => item.DoneAt == null && item.DueDate <= lastSoonDate, cancellationToken);
        return TypedResults.Ok(new RemindersResponse(
            new PagedList<ReminderResponse>(items, request.Page, request.PageSize, totalCount), dueCount));
    }

    private static ReminderStatus GetStatus(DateOnly? dueDate, DateOnly today) =>
        dueDate is not { } date ? ReminderStatus.NoDate
        : date < today ? ReminderStatus.Overdue
        : date <= today.AddDays(SoonDays) ? ReminderStatus.DueSoon
        : ReminderStatus.Later;
}
