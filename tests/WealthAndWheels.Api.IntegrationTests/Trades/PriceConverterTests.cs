using WealthAndWheels.Api.Features.Trades.Prices;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

public sealed class PriceConverterTests
{
    [Theory]
    [InlineData("12.5", PriceUnit.Pounds, "12.5", "GBP")]
    [InlineData("1250", PriceUnit.Pence, "12.5", "GBP")]
    [InlineData("0.12345678", PriceUnit.Pence, "0.0012345678", "GBP")]
    [InlineData("12.5", PriceUnit.Dollars, "12.5", "USD")]
    [InlineData("1250", PriceUnit.Cents, "12.5", "USD")]
    public void Convert_ReturnsMajorUnits(string price, PriceUnit unit, string expected, string currency) =>
        PriceConverter.Convert(Parse(price), unit).ShouldBe(new MajorUnitPrice(Parse(expected), currency));

    [Theory]
    [InlineData("GBp", "GBP", "1.25")]
    [InlineData("GBX", "GBP", "1.25")]
    [InlineData("ZAc", "ZAR", "1.25")]
    [InlineData("ILA", "ILS", "1.25")]
    [InlineData("GBP", "GBP", "125")]
    [InlineData("SEK", "SEK", "125")]
    public void Convert_KnowsTheCodesOfAPriceProvider(string code, string currency, string expected) =>
        PriceConverter.Convert(125m, code).ShouldBe(new MajorUnitPrice(Parse(expected), currency));

    [Fact]
    public void Convert_Throws_WhenTheUnitIsUnknown() =>
        Should.Throw<ArgumentOutOfRangeException>(() => PriceConverter.Convert(1m, (PriceUnit)99));

    private static decimal Parse(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
