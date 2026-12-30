using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.GetCurrent;

/// <summary>Loads the holdings, and what the <see cref="CurrentGrouper"/> needs to value them.</summary>
public sealed class CurrentReader(HoldingReader holdingReader, PriceReader priceReader, AppDbContext dbContext)
{
    public async Task<(List<Holding> Holdings, CurrentGrouper Grouper)> GetAsync(CancellationToken cancellationToken) => (
        (await holdingReader.CalculateAsync(cancellationToken)).Holdings,
        new CurrentGrouper(
            await holdingReader.GetNamesAsync(cancellationToken),
            await dbContext.Set<Security>().AsNoTracking().ToDictionaryAsync(item => item.Id, cancellationToken),
            await priceReader.GetAsync(cancellationToken),
            await dbContext.Set<SellPlan>().AsNoTracking().ToListAsync(cancellationToken),
            await dbContext.Set<Reminder>().AsNoTracking()
                .Where(item => item.DoneAt == null && item.SecurityId != null).ToListAsync(cancellationToken),
            DateTimeOffset.UtcNow));
}
