using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.SaveReminder;

/// <summary>Adds a reminder, or changes one. Also marks it as done, or moves it back.</summary>
public sealed class SaveReminderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPut("/reminders", HandleAsync)
            .WithName("SaveReminder")
            .WithValidation<SaveReminderRequest>();

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        SaveReminderRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (request.SecurityId is { } securityId
            && !await dbContext.Set<Security>().AnyAsync(item => item.Id == securityId, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var text = request.Text.Trim();
        Reminder? reminder;
        if (request.Id is { } id)
        {
            reminder = await dbContext.Set<Reminder>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (reminder is null)
            {
                return TypedResults.NotFound();
            }
        }
        else
        {
            reminder = new Reminder { Text = text };
            dbContext.Add(reminder);
        }

        (reminder.Text, reminder.SecurityId, reminder.Plan) = (text, request.SecurityId, request.Plan);
        (reminder.DueDate, reminder.IsDateGuess) = (request.DueDate, request.IsDateGuess);
        reminder.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        reminder.DoneAt = request.IsDone ? reminder.DoneAt ?? DateTimeOffset.UtcNow : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}

/// <summary>Without an ID, a reminder is added. With one, all its values are replaced.</summary>
public sealed record SaveReminderRequest(
    string Text,
    Guid? Id = null,
    Guid? SecurityId = null,
    DateOnly? DueDate = null,
    bool IsDateGuess = false,
    ReminderPlan? Plan = null,
    string? Comment = null,
    bool IsDone = false);
