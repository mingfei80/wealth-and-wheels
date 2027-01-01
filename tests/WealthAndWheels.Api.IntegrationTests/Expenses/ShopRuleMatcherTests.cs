using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.Sorting;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

public sealed class ShopRuleMatcherTests
{
    [Theory]
    [InlineData("Shop A Petrol 12", "SHOP A PETROL", "SHOP A", "SHOP A PETROL")] // Same place: the longer one.
    [InlineData("ATM SHOP A TOWN", "SHOP A", "ATM", "ATM")] // The first one, although it is shorter.
    [InlineData("PAY *SHOP A", "SHOP A", "TOWN", "SHOP A")]
    [InlineData("SHOP AB", "SHOP A", "TOWN", "SHOP A")] // The end of a word is free, for "SHOP" and "SHOPS".
    [InlineData("WORKSHOP SHOP", "SHOP", "OTHER", "SHOP")] // Found at the second place.
    public void Find_ReturnsTheBestRule(string description, string first, string second, string expected)
    {
        // The order of the rules must not matter.
        CreateMatcher(first, second).Find(description)!.MatchText.ShouldBe(expected);
        CreateMatcher(second, first).Find(description)!.MatchText.ShouldBe(expected);
    }

    [Theory]
    [InlineData("WORKSHOP", "SHOP")]
    [InlineData("INNER", "INN")]
    [InlineData("DINNER", "INN")]
    [InlineData("INN2", "INN")]
    [InlineData("SHOP", "SHOP A")]
    public void Find_ReturnsNull_WhenTheTextIsNotAWordOfItsOwn(string description, string text) =>
        CreateMatcher(text).Find(description).ShouldBeNull();

    [Theory]
    [InlineData("TOWN INN")]
    [InlineData("inn*123")]
    [InlineData("INNER INN")]
    public void Find_ReturnsAShortRule_WhenItIsAWholeWord(string description) =>
        CreateMatcher("INN").Find(description).ShouldNotBeNull();

    [Fact]
    public void Sort_GivesTheRuleToThePayment_AndTakesItAwayWithoutOne()
    {
        var categoryId = Guid.NewGuid();
        var payment = new Payment { Description = "SHOP A 12" };

        new ShopRuleMatcher([new ShopRule { MatchText = "SHOP A", ShopName = "Shop A", CategoryId = categoryId }]).Sort(payment);
        (payment.ShopName, payment.Type, payment.CategoryId).ShouldBe(("Shop A", PaymentType.Spending, categoryId));

        new ShopRuleMatcher([new ShopRule { MatchText = "SHOP", Type = PaymentType.Moved }]).Sort(payment);
        (payment.ShopName, payment.Type, payment.CategoryId).ShouldBe((null, PaymentType.Moved, null));

        new ShopRuleMatcher([]).Sort(payment);
        (payment.ShopName, payment.Type, payment.CategoryId).ShouldBe((null, PaymentType.Spending, null));
    }

    [Fact]
    public void Sort_ChangesNothing_WhenThePaymentIsSetByHand()
    {
        var payment = new Payment { Description = "SHOP A", ShopName = "Mine", Type = PaymentType.Moved, IsSetByHand = true };

        new ShopRuleMatcher([new ShopRule { MatchText = "SHOP A", CategoryId = Guid.NewGuid() }]).Sort(payment);

        (payment.ShopName, payment.Type, payment.CategoryId).ShouldBe(("Mine", PaymentType.Moved, null));
    }

    private static ShopRuleMatcher CreateMatcher(params string[] texts) =>
        new(texts.Select(text => new ShopRule { MatchText = text }));
}
