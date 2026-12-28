using System.Linq.Expressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.CreateTransaction;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades;

/// <summary>What adding and changing a transaction by hand have in common.</summary>
public static class TransactionInput
{
    /// <summary>Typed in by the user. An imported row always has a reference or a hash, and can't be changed here.</summary>
    public static readonly Expression<Func<AccountTransaction, bool>> IsManual =
        transaction => transaction.SourceReference == null && transaction.RowHash == null;

    /// <summary>The foreign keys don't check the owner. These queries do, through the user filter.</summary>
    public static async Task<bool> AreLinksFoundAsync(
        this AppDbContext dbContext, CreateTransactionRequest request, CancellationToken cancellationToken) =>
        await dbContext.Set<Account>().AnyAsync(account => account.Id == request.AccountId, cancellationToken)
        && (request.SecurityId is null
            || await dbContext.Set<Security>().AnyAsync(security => security.Id == request.SecurityId, cancellationToken));

    /// <summary>
    /// Why a transaction can't be changed or deleted. A buyout takes its account and amount from its payment, and an
    /// approved sale has the figures of its sell.
    /// </summary>
    public static async Task<ValidationProblem?> FindUseAsync(
        this AppDbContext dbContext, Guid transactionId, CancellationToken cancellationToken)
    {
        if (await dbContext.Set<CompanyEvent>().AnyAsync(item => item.CashAccountTransactionId == transactionId, cancellationToken))
        {
            return TradesRules.EventProblem("A company event uses this payment. Delete the event first.");
        }

        return await dbContext.Set<ApprovedSale>().AnyAsync(item => item.AccountTransactionId == transactionId, cancellationToken)
            ? TradesRules.SaleProblem("This sale is approved. Undo the approval first.")
            : null;
    }

    public static void CopyTo(this CreateTransactionRequest request, AccountTransaction transaction)
    {
        var price = request.UnitPrice is { } entered ? PriceConverter.Convert(entered.Amount, entered.Unit) : null;

        transaction.AccountId = request.AccountId;
        transaction.SecurityId = request.SecurityId;
        transaction.Type = request.Type;
        transaction.TradeDate = request.TradeDate;
        transaction.Quantity = request.Quantity;
        transaction.UnitPrice = price?.Amount;
        transaction.PriceCurrency = price?.Currency;
        transaction.DisplayPriceUsd = request.DisplayPriceUsd;
        transaction.FeesGbp = request.FeesGbp;
        transaction.AmountGbp = IsCashOut(request.Type) ? -request.AmountGbp : request.AmountGbp;
        transaction.Note = request.Note;
    }

    private static bool IsCashOut(TransactionType type) =>
        type is TransactionType.Buy or TransactionType.Fee or TransactionType.Tax or TransactionType.Withdrawal;
}
