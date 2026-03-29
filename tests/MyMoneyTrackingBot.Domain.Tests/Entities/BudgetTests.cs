using FluentAssertions;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class BudgetTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void Create_SetsAllProperties()
    {
        // Act
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "Family",
            currency: "USD");

        // Assert
        budget.Id.Should().NotBe(Guid.Empty);
        budget.OwnerId.Should().Be(OwnerId);
        budget.Name.Should().Be("Family");
        budget.Currency.Should().Be("USD");
        budget.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public void Create_NormalizesCurrencyToUppercase()
    {
        // Act
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "Test",
            currency: "eur");

        // Assert
        budget.Currency.Should().Be("EUR");
    }

    [Fact]
    public void Create_TrimsName()
    {
        // Act
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "  Family  ",
            currency: "USD");

        // Assert
        budget.Name.Should().Be("Family");
    }

    [Fact]
    public void Create_DefaultsIsPersonalToFalse()
    {
        // Act
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "Work",
            currency: "USD");

        // Assert
        budget.IsPersonal.Should().BeFalse();
    }

    [Fact]
    public void Create_WithIsPersonalTrue_SetsIsPersonalTrue()
    {
        // Act
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "Personal",
            currency: "EUR",
            isPersonal: true);

        // Assert
        budget.IsPersonal.Should().BeTrue();
    }

    [Fact]
    public void Create_WithEmptyOwnerId_ThrowsArgumentException()
    {
        // Act
        var act = () => Budget.Create(
            ownerId: Guid.Empty,
            name: "Test",
            currency: "USD");

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyOrWhitespaceName_ThrowsArgumentException(string name)
    {
        // Act
        var act = () => Budget.Create(
            ownerId: OwnerId,
            name: name,
            currency: "USD");

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithInvalidCurrency_ThrowsArgumentException(string currency)
    {
        // Act
        var act = () => Budget.Create(
            ownerId: OwnerId,
            name: "Test",
            currency: currency);

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
