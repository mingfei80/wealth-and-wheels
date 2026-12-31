using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.DeleteReminder;

/// <summary>Removes a reminder for good. One that is done can stay in the archive instead.</summary>
public sealed class DeleteReminderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapDelete("/reminders/{id:guid}", HandleAsync)
            .WithName("DeleteReminder");

    private static async Task<Results<NoContent, NotFound>> HandleAsync(
        Guid id, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var reminder = await dbContext.Set<Reminder>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (reminder is null)
        {
            return TypedResults.NotFound();
        }

        dbContext.Remove(reminder);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
