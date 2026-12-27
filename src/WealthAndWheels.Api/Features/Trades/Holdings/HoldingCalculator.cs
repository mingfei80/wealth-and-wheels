using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.Holdings;

/// <summary>Works out the shares held in each account, from the trades and the company events.</summary>
public static class HoldingCalculator
{
    /// <summary>Returns the open holdings, and closed ones with a warning.</summary>
    public static List<Holding> Calculate(IReadOnlyList<AccountTransaction> transactions, IReadOnlyList<CompanyEvent> events)
    {
        var holdings = new Dictionary<(Guid AccountId, Guid SecurityId), Holding>();

        // On one day: events first, then buys, then sells.
        var steps = events
            .Select(item => (Date: item.EffectiveDate, Order: 0, Apply: (Action)(() => Apply(item))))
            .Concat(transactions
                .Where(item => item.Type is TransactionType.Buy or TransactionType.Sell)
                .Select(item => (Date: item.TradeDate, Order: item.Type == TransactionType.Buy ? 1 : 2, Apply: (Action)(() => ApplyTrade(item)))));
        foreach (var step in steps.OrderBy(step => step.Date).ThenBy(step => step.Order))
        {
            step.Apply();
        }

        var usedPayments = events.Select(item => item.CashAccountTransactionId).ToHashSet();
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

        return [.. holdings.Values.Where(item => item.Quantity != 0 || item.HasWarning)];

        void ApplyTrade(AccountTransaction trade) => Add(
            trade.AccountId, trade.SecurityId!.Value,
            trade.Type == TransactionType.Buy ? trade.Quantity!.Value : -trade.Quantity!.Value,
            trade.TradeDate);

        void Apply(CompanyEvent item)
        {
            foreach (var holding in holdings.Values.Where(holding => holding.SecurityId == item.SecurityId && holding.Quantity != 0).ToList())
            {
                var (accountId, securityId, quantity) = (holding.AccountId, holding.SecurityId, holding.Quantity);
                switch (item.Type)
                {
                    case CompanyEventType.Split:
                        Add(accountId, securityId, Exchange(quantity, item) - quantity, item.EffectiveDate);
                        break;
                    case CompanyEventType.Merger:
                        Add(accountId, securityId, -quantity, item.EffectiveDate);
                        Add(accountId, item.NewSecurityId!.Value, Exchange(quantity, item), item.EffectiveDate);
                        break;
                    case CompanyEventType.Buyout when accountId == item.CashAccountTransaction!.AccountId:
                        Add(accountId, securityId, -(item.Quantity ?? quantity), item.EffectiveDate);
                        break;
                    case CompanyEventType.WriteOff:
                        Add(accountId, securityId, -quantity, item.EffectiveDate);
                        break;
                }
            }
        }

        void Add(Guid accountId, Guid securityId, decimal change, DateOnly date)
        {
            var holding = Get(accountId, securityId);
            var quantity = holding.Quantity + change;
            holdings[(accountId, securityId)] = holding with
            {
                Quantity = quantity,
                OversoldDate = holding.OversoldDate ?? (quantity < 0 ? date : null),
            };
        }

        Holding Get(Guid accountId, Guid securityId) =>
            holdings.GetValueOrDefault((accountId, securityId)) ?? new Holding(accountId, securityId, 0);
    }

    /// <summary>Multiplies first, so 134 old shares for 5.96 new ones gives exactly 5.96.</summary>
    private static decimal Exchange(decimal quantity, CompanyEvent item) =>
        Math.Round(quantity * item.SharesAfter!.Value / item.SharesBefore!.Value, 10);
}

public sealed record Holding(Guid AccountId, Guid SecurityId, decimal Quantity)
{
    /// <summary>The first day on which more shares had gone than were held. An event or a file is probably missing.</summary>
    public DateOnly? OversoldDate { get; init; }

    /// <summary>A company payment that no event uses, so the shares it was for may still be counted.</summary>
    public OpenPayment? OpenPayment { get; init; }

    public bool HasWarning => OversoldDate is not null || OpenPayment is not null;
}

public sealed record OpenPayment(Guid TransactionId, DateOnly Date, decimal AmountGbp);
