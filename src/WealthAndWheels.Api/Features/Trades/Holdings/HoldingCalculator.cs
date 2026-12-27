using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>Works out the shares held in each account, their cost and every sale, from the trades and the company events.</summary>
public static class HoldingCalculator
{
    public static HoldingResult Calculate(IReadOnlyList<AccountTransaction> transactions, IReadOnlyList<CompanyEvent> events)
    {
        var holdings = new Dictionary<(Guid AccountId, Guid SecurityId), Holding>();
        var sales = new List<Sale>();

        // On one day: events first, then buys, then sells. The id keeps the order, and so the pennies, always the same.
        var steps = events
            .Select(item => (Date: item.EffectiveDate, Order: 0, item.Id, Apply: (Action)(() => Apply(item))))
            .Concat(transactions
                .Where(item => item.Type is TransactionType.Buy or TransactionType.Sell)
                .Select(item => (Date: item.TradeDate, Order: item.Type == TransactionType.Buy ? 1 : 2, item.Id, Apply: (Action)(() => ApplyTrade(item)))));
        foreach (var step in steps.OrderBy(step => step.Date).ThenBy(step => step.Order).ThenBy(step => step.Id))
        {
            step.Apply();
        }

        // A buyout that found no shares used nothing, so its payment still needs attention.
        var soldByEvent = sales.Select(sale => sale.CompanyEventId).ToHashSet();
        var usedPayments = events.Where(item => soldByEvent.Contains(item.Id)).Select(item => item.CashAccountTransactionId).ToHashSet();
        foreach (var payment in transactions
            .Where(item => item.Type == TransactionType.CompanyPayment && item.SecurityId is not null && !usedPayments.Contains(item.Id))
            .OrderByDescending(item => item.TradeDate))
        {
            // The oldest one is shown first. The next one appears when it is dealt with.
            var holding = Get(payment.AccountId, payment.SecurityId!.Value);
            holdings[(holding.AccountId, holding.SecurityId)] = holding with
            {
                OpenPayment = new OpenPayment(payment.Id, payment.TradeDate, payment.AmountGbp),
            };
        }

        return new HoldingResult([.. holdings.Values.Where(item => item.Quantity != 0 || item.HasWarning)], sales);

        void ApplyTrade(AccountTransaction trade)
        {
            var holding = Get(trade.AccountId, trade.SecurityId!.Value);
            if (trade.Type == TransactionType.Buy)
            {
                Add(holding, trade.Quantity!.Value, -trade.AmountGbp, trade.TradeDate);
            }
            else
            {
                Sell(holding, trade.Quantity!.Value, trade.AmountGbp, trade.TradeDate, transactionId: trade.Id);
            }
        }

        void Apply(CompanyEvent item)
        {
            foreach (var holding in holdings.Values.Where(holding => holding.SecurityId == item.SecurityId && holding.Quantity > 0).ToList())
            {
                switch (item.Type)
                {
                    case CompanyEventType.Split:
                        Save(holding with { Quantity = Exchange(holding.Quantity, item) });
                        break;
                    case CompanyEventType.Merger:
                        Save(holding with { Quantity = 0, CostGbp = 0 });
                        // The cost moves, so a warning about it moves too.
                        var replacement = Get(holding.AccountId, item.NewSecurityId!.Value);
                        Add(
                            replacement with { OversoldDate = replacement.OversoldDate ?? holding.OversoldDate },
                            Exchange(holding.Quantity, item), holding.CostGbp, holding.OpenedDate);
                        break;
                    case CompanyEventType.Buyout when holding.AccountId == item.CashAccountTransaction!.AccountId:
                        Sell(
                            holding, item.Quantity ?? holding.Quantity, item.CashAccountTransaction.AmountGbp, item.EffectiveDate, companyEventId: item.Id);
                        break;
                    case CompanyEventType.WriteOff:
                        Sell(holding, holding.Quantity, 0, item.EffectiveDate, companyEventId: item.Id);
                        break;
                }
            }
        }

        void Add(Holding holding, decimal quantity, decimal costGbp, DateOnly openedDate) => Save(holding with
        {
            Quantity = holding.Quantity + quantity,
            CostGbp = holding.CostGbp + costGbp,
            OpenedDate = holding.Quantity > 0 && holding.OpenedDate < openedDate ? holding.OpenedDate : openedDate,
        });

        void Sell(
            Holding holding, decimal quantity, decimal proceedsGbp, DateOnly date, Guid? transactionId = null, Guid? companyEventId = null)
        {
            // Average cost. The last shares take what is left, so no pennies are lost to rounding.
            var costGbp = quantity >= holding.Quantity ? holding.CostGbp : Math.Round(holding.CostGbp * quantity / holding.Quantity, 6);
            var after = holding with
            {
                Quantity = holding.Quantity - quantity,
                CostGbp = holding.CostGbp - costGbp,
                OversoldDate = holding.OversoldDate ?? (quantity > holding.Quantity ? date : null),
            };
            Save(after);
            sales.Add(new Sale(
                holding.AccountId, holding.SecurityId, transactionId, companyEventId, date, quantity, proceedsGbp, costGbp,
                holding.Quantity > 0 ? date.DayNumber - holding.OpenedDate.DayNumber : 0, after.OversoldDate is not null));
        }

        void Save(Holding holding) => holdings[(holding.AccountId, holding.SecurityId)] = holding;

        Holding Get(Guid accountId, Guid securityId) =>
            holdings.GetValueOrDefault((accountId, securityId)) ?? new Holding(accountId, securityId, 0);
    }

    /// <summary>Multiplies first, so 134 old shares for 5.96 new ones gives exactly 5.96.</summary>
    private static decimal Exchange(decimal quantity, CompanyEvent item) =>
        Math.Round(quantity * item.SharesAfter!.Value / item.SharesBefore!.Value, 10);
}

/// <param name="Holdings">The open holdings, and closed ones with a warning.</param>
/// <param name="Sales">Every sale, buyout and write-off, oldest first.</param>
public sealed record HoldingResult(List<Holding> Holdings, List<Sale> Sales);

public sealed record Holding(Guid AccountId, Guid SecurityId, decimal Quantity)
{
    /// <summary>What the shares still held cost, including buying fees.</summary>
    public decimal CostGbp { get; init; }

    /// <summary>The first buy since the holding was last empty.</summary>
    public DateOnly OpenedDate { get; init; }

    /// <summary>The first day on which more shares had gone than were held. An event or a file is probably missing.</summary>
    public DateOnly? OversoldDate { get; init; }

    /// <summary>A company payment that no event has turned into a sale, so the shares it was for may still be counted.</summary>
    public OpenPayment? OpenPayment { get; init; }

    public bool HasWarning => OversoldDate is not null || OpenPayment is not null;
}

public sealed record OpenPayment(Guid TransactionId, DateOnly Date, decimal AmountGbp);

/// <summary>
/// Comes from a sell transaction, or from a buyout or write-off. A write-off gives one sale in each account. The days are
/// counted from the first buy of the holding. A warning means that more was sold than held, so the cost can't be right.
/// </summary>
public sealed record Sale(
    Guid AccountId,
    Guid SecurityId,
    Guid? TransactionId,
    Guid? CompanyEventId,
    DateOnly Date,
    decimal Quantity,
    decimal ProceedsGbp,
    decimal CostGbp,
    int DaysHeld,
    bool HasWarning);
