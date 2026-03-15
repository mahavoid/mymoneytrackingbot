using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class CategoryTests
{
    [Fact]
    public void CreateSystem_SetsSystemProperties()
    {
        var category = Category.CreateSystem(
            name: "Food",
            keywords: ["groceries", "supermarket"]);

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Food", category.Name);
        Assert.Equal(Option.None<Guid>(), category.BudgetId);
        Assert.True(category.IsSystem);
        Assert.Contains("groceries", category.Keywords);
        Assert.Contains("supermarket", category.Keywords);
        Assert.NotEqual(default, category.CreatedAt);
    }

    [Fact]
    public void CreateSystem_EmptyKeywords_ReturnsEmptyList()
    {
        var category = Category.CreateSystem(
            name: "Other",
            keywords: []);
        Assert.Empty(category.Keywords);
    }

    [Fact]
    public void CreateSystem_LowercasesKeywords()
    {
        var category = Category.CreateSystem(
            name: "Food",
            keywords: ["Groceries", "SUPERMARKET"]);
        Assert.All(category.Keywords, k => Assert.Equal(k, k.ToLowerInvariant()));
    }

    [Fact]
    public void CreateCustom_SetsBudgetIdAndNotSystem()
    {
        var budgetId = Guid.NewGuid();
        var category = Category.CreateCustom(
            budgetId: budgetId,
            name: "Rent",
            keywords: ["rent", "lease"]);

        Assert.Equal(budgetId.Some(), category.BudgetId);
        Assert.False(category.IsSystem);
        Assert.Contains("rent", category.Keywords);
    }

    [Fact]
    public void CreateCustom_WithEmptyBudgetId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Category.CreateCustom(
                budgetId: Guid.Empty,
                name: "Test",
                keywords: []));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateSystem_WithEmptyOrWhitespaceName_ThrowsArgumentException(string name)
    {
        Assert.Throws<ArgumentException>(() => Category.CreateSystem(
            name: name,
            keywords: []));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateCustom_WithEmptyOrWhitespaceName_ThrowsArgumentException(string name)
    {
        var budgetId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => Category.CreateCustom(
            budgetId: budgetId,
            name: name,
            keywords: []));
    }

    [Fact]
    public void CreateSystem_TrimsName()
    {
        var category = Category.CreateSystem(
            name: "  Food  ",
            keywords: []);
        Assert.Equal("Food", category.Name);
    }
}
