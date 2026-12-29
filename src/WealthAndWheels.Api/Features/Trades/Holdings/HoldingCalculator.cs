using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>Works out the shares held in each account, their cost, their income and every sale, from the transactions and the company events.</summary>
public static class HoldingCalculator
{
    public static HoldingResult Calculate(
        IReadOnlyList<AccountTransaction> transactions,
        IReadOnlyList<CompanyEvent> events,
        IReadOnlyDictionary<Guid, TradeEstimate>? estimates = null)
    {
        var holdings = new Dictionary<(Guid AccountId, Guid SecurityId), Holding>();
        var sales = new List<Sale>();
        var otherIncome = new List<OtherIncome>();

        // On one day: events first, then buys, income and sells. The id keeps the order, and so the pennies, always the same.
        var steps = events
            .Select(item => (Date: item.EffectiveDate, Order: 0, item.Id, Apply: (Action)(() => Apply(item))))
            .Concat(transactions
                .Where(item => item.SecurityId is not null
                    && item.Type is TransactionType.Buy or TransactionType.Sell or TransactionType.Dividend or TransactionType.Bonus)
                .Select(item => (
                    Date: item.TradeDate,
                    Order: item.Type switch { TransactionType.Buy => 1, TransactionType.Sell => 3, _ => 2 },
                    item.Id,
                    Apply: (Action)(() => ApplyTransaction(item)))));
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

        return new HoldingResult([.. holdings.Values.Where(item => item.Quantity != 0 || item.HasWarning)], sales, otherIncome);

        void ApplyTransaction(AccountTransaction item)
        {
            var holding = Get(item.AccountId, item.SecurityId!.Value);
            var line = HoldingLine.From(item, estimates?.GetValueOrDefault(item.Id));
            switch (item.Type)
            {
                case TransactionType.Buy:
                    Add(holding, item.Quantity!.Value, line.AmountGbp, item.TradeDate, [line]);
                    break;
                case TransactionType.Sell:
                    Sell(holding, line, transactionId: item.Id);
                    break;
                default:
                    AddIncome(holding, line);
                    break;
            }
        }

        void Apply(CompanyEvent item)
        {
            foreach (var holding in holdings.Values.Where(holding => holding.SecurityId == item.SecurityId && holding.Quantity > 0).ToList())
            {
                switch (item.Type)
                {
                    case CompanyEventType.Split:
                        var split = HoldingLine.From(item, HoldingLineType.Split, Exchange(holding.Quantity, item));
                        Save(holding with { Quantity = split.Quantity!.Value, Lines = [.. holding.Lines, split] });
                        break;
                    case CompanyEventType.Merger:
                        Save(holding with { Quantity = 0, CostGbp = 0, Lines = [] });
                        // The cost moves, so a warning about it moves too.
                        var replacement = Get(holding.AccountId, item.NewSecurityId!.Value);
                        var merger = HoldingLine.From(item, HoldingLineType.Merger, Exchange(holding.Quantity, item));
                        Add(
                            replacement with { OversoldDate = replacement.OversoldDate ?? holding.OversoldDate },
                            merger.Quantity!.Value, holding.CostGbp, holding.OpenedDate, [.. holding.Lines, merger]);
                        break;
                    case CompanyEventType.Buyout when holding.AccountId == item.CashAccountTransaction!.AccountId:
                        var buyout = HoldingLine.From(item, HoldingLineType.Buyout, item.Quantity ?? holding.Quantity);
                        Sell(holding, buyout with { AmountGbp = item.CashAccountTransaction.AmountGbp }, companyEventId: item.Id);
                        break;
                    case CompanyEventType.WriteOff:
                        Sell(holding, HoldingLine.From(item, HoldingLineType.WriteOff, holding.Quantity), companyEventId: item.Id);
                        break;
                }
            }
        }

        void Add(Holding holding, decimal quantity, decimal costGbp, DateOnly openedDate, List<HoldingLine> lines) => Save(holding with
        {
            Quantity = holding.Quantity + quantity,
            CostGbp = holding.CostGbp + costGbp,
            OpenedDate = holding.Quantity > 0 && holding.OpenedDate < openedDate ? holding.OpenedDate : openedDate,
            Lines = [.. holding.Lines, .. lines],
        });

        void Sell(Holding holding, HoldingLine sold, Guid? transactionId = null, Guid? companyEventId = null)
        {
            // Average cost. The last shares take what is left, so no pennies are lost to rounding.
            var quantity = sold.Quantity!.Value;
            var isAll = quantity >= holding.Quantity;
            var costGbp = isAll ? holding.CostGbp : Math.Round(holding.CostGbp * quantity / holding.Quantity, 6);
            var parts = isAll ? [] : holding.Lines.Select(line => line.Divide(quantity, holding.Quantity)).ToList();
            var after = holding with
            {
                Quantity = holding.Quantity - quantity,
                CostGbp = holding.CostGbp - costGbp,
                Lines = [.. parts.Select(part => part.Left)],
                OversoldDate = holding.OversoldDate ?? (quantity > holding.Quantity ? sold.Date : null),
            };
            Save(after);
            sales.Add(new Sale(
                holding.AccountId, holding.SecurityId, transactionId, companyEventId, sold.Date, quantity, sold.AmountGbp, costGbp,
                holding.Quantity > 0 ? sold.Date.DayNumber - holding.OpenedDate.DayNumber : 0, after.OversoldDate is not null)
            {
                Lines = [.. isAll ? holding.Lines : parts.Select(part => part.Sold), sold],
            });
        }

        // A dividend can arrive weeks after the shares are gone. It belongs to the last sale, but never changes an earlier year.
        void AddIncome(Holding holding, HoldingLine income)
        {
            if (holding.Quantity > 0)
            {
                Save(holding with { Lines = [.. holding.Lines, income] });
                return;
            }

            var last = sales.FindLastIndex(sale => sale.AccountId == holding.AccountId && sale.SecurityId == holding.SecurityId);
            if (last >= 0 && sales[last].Date.Year == income.Date.Year)
            {
                sales[last] = sales[last] with { Lines = [.. sales[last].Lines, income] };
            }
            else
            {
                otherIncome.Add(new OtherIncome(holding.AccountId, income));
            }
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
/// <param name="OtherIncome">Paid when no shares were held, and not in the year of the last sale.</param>
public sealed record HoldingResult(List<Holding> Holdings, List<Sale> Sales, List<OtherIncome> OtherIncome);

public sealed record Holding(Guid AccountId, Guid SecurityId, decimal Quantity)
{
    /// <summary>What the shares still held cost, including buying fees.</summary>
    public decimal CostGbp { get; init; }

    /// <summary>The first buy since the holding was last empty.</summary>
    public DateOnly OpenedDate { get; init; }

    /// <summary>What happened to the shares still held. After a part is sold, only what belongs to the rest.</summary>
    public IReadOnlyList<HoldingLine> Lines { get; init; } = [];

    public decimal IncomeGbp => Lines.Where(line => line.IsIncome).Sum(line => line.AmountGbp);

    /// <summary>Of the buys. Already included in the cost.</summary>
    public decimal ChargesGbp => Lines.Sum(line => line.ChargesGbp);

    /// <summary>An estimate, and not in <see cref="ChargesGbp"/>.</summary>
    public decimal HiddenChargesGbp => Lines.Sum(line => line.Estimate?.HiddenChargesGbp ?? 0);

    /// <summary>The first day on which more shares had gone than were held. An event or a file is probably missing.</summary>
    public DateOnly? OversoldDate { get; init; }

    /// <summary>A company payment that no event has turned into a sale, so the shares it was for may still be counted.</summary>
    public OpenPayment? OpenPayment { get; init; }

    public bool HasWarning => OversoldDate is not null || OpenPayment is not null;
}

public sealed record OpenPayment(Guid TransactionId, DateOnly Date, decimal AmountGbp);

public sealed record OtherIncome(Guid AccountId, HoldingLine Line);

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
    bool HasWarning)
{
    /// <summary>The sale itself, and its part of everything that happened to the shares.</summary>
    public IReadOnlyList<HoldingLine> Lines { get; init; } = [];

    /// <summary>Dividends and bonuses on the sold shares. They aren't in the proceeds.</summary>
    public decimal IncomeGbp => Lines.Where(line => line.IsIncome).Sum(line => line.AmountGbp);

    /// <summary>Dealing fees, stamp duty and currency charges. For information: the cost and the proceeds already include them.</summary>
    public decimal ChargesGbp => Lines.Sum(line => line.ChargesGbp);

    /// <summary>An estimate, and not in <see cref="ChargesGbp"/>.</summary>
    public decimal HiddenChargesGbp => Lines.Sum(line => line.Estimate?.HiddenChargesGbp ?? 0);
}
