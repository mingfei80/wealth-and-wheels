using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetCurrent;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Current in the currency of the shares. Needs no database. All companies and numbers are made up.</summary>
public sealed class ShareFiguresTests
{
    private static readonly Account _account = new() { Id = Guid.NewGuid(), Code = "A1", Name = "Made-up account" };
    private static readonly Account _otherAccount = new() { Id = Guid.NewGuid(), Code = "A2", Name = "Made-up account" };
    private static readonly Guid _company = Guid.NewGuid();
    private static readonly Guid _oldCompany = Guid.NewGuid();

    [Fact]
    public void ForeignShares_CostTheirOwnPrice_AndASaleTakesItsPart()
    {
        // 10 shares at 100 dollars and 10 at 130. A quarter of both is sold. The other 15 are worth 160 dollars each.
        var group = Show(
            [Buy(1, 10, 100), Buy(2, 10, 130), Trade(TransactionType.Dividend, 3, null), Trade(TransactionType.Sell, 4, 5)], price: 160);

        group.ShareFigures.ShouldBe(new ShareFigures("USD", new ShareCost(1725, false), 2400, 675, 39.13m));
        group.Holdings.Single().Lines.Select(line => (line.Type, line.ShareCost?.Amount)).ShouldBe(
            [(HoldingLineType.Buy, 750), (HoldingLineType.Buy, 975), (HoldingLineType.Dividend, null)]);
    }

    [Fact]
    public void Split_KeepsTheCost() =>
        Show([Buy(1, 2, 1000)], price: 120, companyEvent: Event(CompanyEventType.Split, _company, before: 1, after: 10)).ShareFigures
            .ShouldBe(new ShareFigures("USD", new ShareCost(2000, false), 2400, 400, 20));

    [Theory]
    [InlineData("USD", 200)]
    [InlineData("EUR", null)]
    public void Merger_KeepsTheCost_WhenBothSharesHaveTheSameCurrency(string oldCurrency, int? expected)
    {
        var merger = Event(CompanyEventType.Merger, _oldCompany, before: 4, after: 1);
        merger.NewSecurityId = _company;

        var figures = Show([Buy(1, 20, 10, oldCurrency, company: _oldCompany)], price: 50, companyEvent: merger).ShareFigures!;

        (figures.Cost?.Amount, figures.Value).ShouldBe((expected, 250));
    }

    [Fact]
    public void Cost_IsUnknown_WhenOneBuyHasNoPrice() =>
        Show([Buy(1, 1, 100), Trade(TransactionType.Buy, 2, 1)], price: 150).ShareFigures.ShouldBe(new ShareFigures("USD", null, 300, null, null));

    [Fact]
    public void Cost_IsShown_WhenTheSharesHaveNoPriceNow() =>
        Show([Buy(1, 2, 100)], price: null).ShareFigures.ShouldBe(new ShareFigures("USD", new ShareCost(200, false), null, null, null));

    [Fact]
    public void FreeShares_HaveNoPercent() =>
        Show([Buy(1, 2, 0)], price: 30).ShareFigures.ShouldBe(new ShareFigures("USD", new ShareCost(0, false), 60, 60, null));

    [Fact]
    public void SharesInPounds_CostWhatWasPaid()
    {
        // Paid 100 pounds, charges included.
        var holding = Show([Buy(1, 2, 45, "GBP"), Trade(TransactionType.Dividend, 3, null)], price: 60, currency: "GBP").Holdings.Single();

        holding.ShareFigures.ShouldBe(new ShareFigures("GBP", new ShareCost(100, false), 120, 20, 20));
        holding.Lines[0].ShareCost.ShouldBe(new ShareCost(100, false));
    }

    [Fact]
    public void ACompanyInTwoAccounts_IsAddedUp_ButAnAccountIsNot()
    {
        Show([Buy(1, 1, 100), Buy(2, 3, 120, account: _otherAccount)], price: 115).ShareFigures
            .ShouldBe(new ShareFigures("USD", new ShareCost(460, false), 460, 0, 0));

        Show([Buy(1, 1, 100)], price: 115, groupBy: CurrentGrouping.Account).ShareFigures.ShouldBeNull();
    }

    /// <summary>The only company or account that is held. No exchange rate is known, because these figures don't need one.</summary>
    private static CurrentGroupResponse Show(
        IReadOnlyList<AccountTransaction> transactions, decimal? price, string currency = "USD", CurrentGrouping groupBy = CurrentGrouping.Company,
        CompanyEvent? companyEvent = null)
    {
        var securities = new[] { _company, _oldCompany }
            .ToDictionary(id => id, id => new Security { Id = id, Name = "Made-up company", QuoteCurrency = "USD" });
        var prices = new[] { price }.OfType<decimal>()
            .ToDictionary(_ => _company, amount => new SecurityPrice { SecurityId = _company, Price = amount, Currency = currency });
        var names = new HoldingNames(
            new[] { _account, _otherAccount }.ToDictionary(account => account.Id), securities.ToDictionary(item => item.Key, item => item.Value.Name));
        return new CurrentGrouper(names, securities, new PriceBook(prices, new Dictionary<string, decimal>()), [], [], DateTimeOffset.UtcNow)
            .Group(HoldingCalculator.Calculate(transactions, companyEvent is null ? [] : [companyEvent]).Holdings, groupBy).ShouldHaveSingleItem();
    }

    private static CompanyEvent Event(CompanyEventType type, Guid company, decimal before, decimal after) => new()
    {
        Type = type,
        SecurityId = company,
        EffectiveDate = new DateOnly(2025, 1, 5),
        SharesBefore = before,
        SharesAfter = after,
    };

    private static AccountTransaction Buy(int day, decimal quantity, decimal price, string currency = "USD", Account? account = null, Guid? company = null)
    {
        var buy = Trade(TransactionType.Buy, day, quantity);
        (buy.UnitPrice, buy.PriceCurrency) = (price, currency);
        (buy.AccountId, buy.SecurityId) = ((account ?? _account).Id, company ?? _company);
        return buy;
    }

    private static AccountTransaction Trade(TransactionType type, int day, decimal? quantity) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = _account.Id,
        SecurityId = _company,
        Type = type,
        TradeDate = new DateOnly(2025, 1, day),
        Quantity = quantity,
        AmountGbp = type == TransactionType.Buy ? -100 : 100,
    };
}
