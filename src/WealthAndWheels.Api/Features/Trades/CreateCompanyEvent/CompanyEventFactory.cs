using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateCompanyEvent;

/// <summary>Turns a request into an event. The preview and saving share it, so they always agree.</summary>
public static class CompanyEventFactory
{
    /// <summary>Null when a company or the payment isn't found, or belongs to someone else.</summary>
    public static async Task<CompanyEvent?> CreateCompanyEventAsync(
        this AppDbContext dbContext, CreateCompanyEventRequest request, CancellationToken cancellationToken)
    {
        var isExchange = request.Type is CompanyEventType.Split or CompanyEventType.Merger;
        var newSecurityId = request.Type == CompanyEventType.Merger ? request.NewSecurityId : null;
        var payment = request.Type != CompanyEventType.Buyout ? null : await dbContext.Set<AccountTransaction>()
            .SingleOrDefaultAsync(
                item => item.Id == request.CashAccountTransactionId
                    && item.Type == TransactionType.CompanyPayment && item.SecurityId == request.SecurityId,
                cancellationToken);

        // The foreign keys don't check the owner. These queries do, through the user filter.
        if (!await dbContext.Set<Security>().AnyAsync(item => item.Id == request.SecurityId, cancellationToken)
            || (newSecurityId is not null && !await dbContext.Set<Security>().AnyAsync(item => item.Id == newSecurityId, cancellationToken))
            || (request.Type == CompanyEventType.Buyout && payment is null))
        {
            return null;
        }

        return new CompanyEvent
        {
            SecurityId = request.SecurityId,
            Type = request.Type,
            EffectiveDate = request.EffectiveDate,
            SharesBefore = isExchange ? request.SharesBefore : null,
            SharesAfter = isExchange ? request.SharesAfter : null,
            NewSecurityId = newSecurityId,
            CashAccountTransactionId = payment?.Id,
            CashAccountTransaction = payment,
            Quantity = payment is null ? null : request.Quantity,
            Note = request.Note,
        };
    }

    /// <summary>Recording a split twice would apply it twice.</summary>
    public static Task<bool> IsAlreadyRecordedAsync(
        this AppDbContext dbContext, CompanyEvent item, CancellationToken cancellationToken) =>
        dbContext.Set<CompanyEvent>().AnyAsync(
            saved => item.CashAccountTransactionId != null
                ? saved.CashAccountTransactionId == item.CashAccountTransactionId
                : saved.SecurityId == item.SecurityId && saved.Type == item.Type && saved.EffectiveDate == item.EffectiveDate,
            cancellationToken);
}
