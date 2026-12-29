using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.SuggestTickers;
using WealthAndWheels.Api.IntegrationTests.Common;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class TickerFinderTests
{
    private readonly FakePriceProvider _provider = new();

    [Theory]
    [InlineData("Acme Systems Inc", "Acme Systems")]
    [InlineData("Acme plc Ordinary 5p Shares", "Acme")]
    [InlineData("Birch Trust plc (The)", "Birch Trust")]
    [InlineData("Acme Funds Plc Robotics UCITS ETF", "Acme Robotics UCITS ETF|Acme Robotics UCITS|Acme Robotics")]
    [InlineData("Cedar Global Fund Class I - Accumulation (GBP)", "Cedar Global Fund I|Cedar Global Fund|Cedar Global")]
    [InlineData("Dogwood Inc A", "Dogwood A|Dogwood")]
    public void SearchTexts_DropTheEndOfTheName(string name, string expected) =>
        TickerFinder.GetSearchTexts([name]).ShouldBe(expected.Split('|'));

    [Fact]
    public async Task MainListing_InTheRightCurrency_ComesFirst()
    {
        _provider.AddQuote("ACM", 2, "USD", "Acme plc");
        _provider.AddQuote("0ACM.F", 2, "EUR", "Acme plc");
        _provider.AddQuote("ACM.L", 1.5m, "GBP", "Acme Public Limited Company");
        _provider.Searches["Acme"] = ["ACM", "0ACM.F", "ACM.L"];

        (await FindAsync("Acme plc", "GBP")).Select(item => (item.Ticker, item.IsLikely)).ShouldBe([("ACM.L", true), ("ACM", false), ("0ACM.F", false)]);
        (await FindAsync("Acme plc", "USD")).Select(item => (item.Ticker, item.IsLikely)).ShouldBe([("ACM", true), ("0ACM.F", false), ("ACM.L", false)]);
    }

    [Fact]
    public async Task ShorterNames_AreTried_UntilTheMainListingIsFound()
    {
        _provider.AddQuote("ACM.SW", 2, "USD", "Acme Platforms");
        _provider.AddQuote("ACM", 2, "USD", "Acme Platforms, Inc.");
        _provider.Searches["Acme Platforms Robotics"] = ["ACM.SW"];
        _provider.Searches["Acme Platforms"] = ["ACM"];

        (await FindAsync("Acme Platforms Robotics Inc", "USD"))[0].ShouldBe(new TickerSuggestion("ACM", "Acme Platforms, Inc.", "Made-up exchange", 2, "USD", true));
    }

    [Theory]
    [InlineData("Dogwood Inc A", "Dogwood Inc.")]
    [InlineData("Dogwood Trading", "Another company")]
    public async Task AnotherShareClass_OrAnotherName_IsNotLikely(string name, string foundName)
    {
        _provider.AddQuote("DOG", 2, "USD", foundName);
        _provider.Searches[TickerFinder.GetSearchTexts([name]).First()] = ["DOG"];

        (await FindAsync(name, "USD")).ShouldHaveSingleItem().IsLikely.ShouldBeFalse();
    }

    [Fact]
    public async Task Accents_DontMatter()
    {
        _provider.AddQuote("ELAN.PA", 90, "EUR", "L'Élan S.A.");
        _provider.Searches["L'Elan"] = ["ELAN.PA"];

        (await FindAsync("L'Elan SA", "EUR")).ShouldHaveSingleItem().IsLikely.ShouldBeTrue();
    }

    [Fact]
    public async Task Isin_IsExact_SoNamesAreNotSearched()
    {
        _provider.AddQuote("ELM.PA", 9, "EUR", "Quite another name");
        _provider.Searches["FR0000MADE01"] = ["ELM.PA"];

        var found = await FindAsync("Elm", "EUR", "FR0000MADE01");

        found.ShouldHaveSingleItem().IsLikely.ShouldBeTrue();
        _provider.Asked.ShouldBe(["FR0000MADE01"]);
    }

    private Task<List<TickerSuggestion>> FindAsync(string name, string currency, string? isin = null) =>
        new TickerFinder(_provider).FindAsync(
            new Security { Name = name, QuoteCurrency = currency, Isin = isin }, TestContext.Current.CancellationToken);
}
