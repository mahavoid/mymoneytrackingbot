using FluentAssertions;
using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class CategoryTests
{
    [Fact]
    public void CreateSystem_SetsSystemProperties()
    {
        // Act
        var category = Category.CreateSystem(
            name: "Food",
            keywords: ["groceries", "supermarket"]);

        // Assert
        category.Id.Should().NotBe(Guid.Empty);
        category.Name.Should().Be("Food");
        category.BudgetId.Should().Be(Option.None<Guid>());
        category.IsSystem.Should().BeTrue();
        category.Keywords.Should().Contain("groceries");
        category.Keywords.Should().Contain("supermarket");
        category.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public void CreateSystem_EmptyKeywords_ReturnsEmptyList()
    {
        // Act
        var category = Category.CreateSystem(
            name: "Other",
            keywords: []);

        // Assert
        category.Keywords.Should().BeEmpty();
    }

    [Fact]
    public void CreateSystem_LowercasesKeywords()
    {
        // Act
        var category = Category.CreateSystem(
            name: "Food",
            keywords: ["Groceries", "SUPERMARKET"]);

        // Assert
        category.Keywords.Should().OnlyContain(k => k == k.ToLowerInvariant());
    }

    [Fact]
    public void CreateCustom_SetsBudgetIdAndNotSystem()
    {
        // Arrange
        var budgetId = Guid.NewGuid();

        // Act
        var category = Category.CreateCustom(
            budgetId: budgetId,
            name: "Rent",
            keywords: ["rent", "lease"]);

        // Assert
        category.BudgetId.Should().Be(budgetId.Some());
        category.IsSystem.Should().BeFalse();
        category.Keywords.Should().Contain("rent");
    }

    [Fact]
    public void CreateCustom_WithEmptyBudgetId_ThrowsArgumentException()
    {
        // Act
        var act = () => Category.CreateCustom(
            budgetId: Guid.Empty,
            name: "Test",
            keywords: []);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateSystem_WithEmptyOrWhitespaceName_ThrowsArgumentException(string name)
    {
        // Act
        var act = () => Category.CreateSystem(
            name: name,
            keywords: []);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateCustom_WithEmptyOrWhitespaceName_ThrowsArgumentException(string name)
    {
        // Arrange
        var budgetId = Guid.NewGuid();

        // Act
        var act = () => Category.CreateCustom(
            budgetId: budgetId,
            name: name,
            keywords: []);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CreateSystem_TrimsName()
    {
        // Act
        var category = Category.CreateSystem(
            name: "  Food  ",
            keywords: []);

        // Assert
        category.Name.Should().Be("Food");
    }
}
