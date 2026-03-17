using FluentAssertions;
using MyMoneyTrackingBot.Domain.ValueObjects;

namespace MyMoneyTrackingBot.Domain.Tests.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void SameAmountAndCurrency_AreEqual()
    {
        // Arrange
        var a = new Money(
            amount: 100m,
            currency: "USD");
        var b = new Money(
            amount: 100m,
            currency: "USD");

        // Assert
        a.Should().Be(b);
    }

    [Fact]
    public void DifferentCurrencies_AreNotEqual()
    {
        // Arrange
        var a = new Money(
            amount: 100m,
            currency: "USD");
        var b = new Money(
            amount: 100m,
            currency: "EUR");

        // Assert
        a.Should().NotBe(b);
    }

    [Fact]
    public void DifferentAmounts_AreNotEqual()
    {
        // Arrange
        var a = new Money(
            amount: 100m,
            currency: "USD");
        var b = new Money(
            amount: 200m,
            currency: "USD");

        // Assert
        a.Should().NotBe(b);
    }

    [Fact]
    public void Currency_IsNormalizedToUppercase()
    {
        // Act
        var m = new Money(
            amount: 50m,
            currency: "eur");

        // Assert
        m.Currency.Should().Be("EUR");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void NonPositiveAmount_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        // Act
        var act = () => new Money(
            amount: amount,
            currency: "USD");

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("US")]
    [InlineData("USDD")]
    public void InvalidCurrency_ThrowsArgumentException(string currency)
    {
        // Act
        var act = () => new Money(
            amount: 100m,
            currency: currency);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ToString_ReturnsFormattedAmountAndCurrency()
    {
        // Arrange
        var m = new Money(
            amount: 500m,
            currency: "USD");

        // Act
        var result = m.ToString();

        // Assert
        result.Should().Be("500.00 USD");
    }
}
