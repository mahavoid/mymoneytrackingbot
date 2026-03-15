namespace MyMoneyTrackingBot.Domain.Tests.ValueObjects;

using MyMoneyTrackingBot.Domain.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void SameAmountAndCurrency_AreEqual()
    {
        var a = new Money(
            amount: 100m,
            currency: "USD");
        var b = new Money(
            amount: 100m,
            currency: "USD");
        Assert.Equal(a, b);
    }

    [Fact]
    public void DifferentCurrencies_AreNotEqual()
    {
        var a = new Money(
            amount: 100m,
            currency: "USD");
        var b = new Money(
            amount: 100m,
            currency: "EUR");
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void DifferentAmounts_AreNotEqual()
    {
        var a = new Money(
            amount: 100m,
            currency: "USD");
        var b = new Money(
            amount: 200m,
            currency: "USD");
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Currency_IsNormalizedToUppercase()
    {
        var m = new Money(
            amount: 50m,
            currency: "eur");
        Assert.Equal("EUR", m.Currency);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void NonPositiveAmount_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(
            amount: amount,
            currency: "USD"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("US")]
    [InlineData("USDD")]
    public void InvalidCurrency_ThrowsArgumentException(string currency)
    {
        Assert.Throws<ArgumentException>(() => new Money(
            amount: 100m,
            currency: currency));
    }

    [Fact]
    public void ToString_ReturnsFormattedAmountAndCurrency()
    {
        var m = new Money(
            amount: 500m,
            currency: "USD");
        Assert.Equal("500.00 USD", m.ToString());
    }
}
