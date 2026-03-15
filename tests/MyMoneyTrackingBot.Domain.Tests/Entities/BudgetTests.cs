namespace MyMoneyTrackingBot.Domain.Tests.Entities;

using MyMoneyTrackingBot.Domain.Entities;

public class BudgetTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void Create_SetsAllProperties()
    {
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "Family",
            currency: "USD");

        Assert.NotEqual(Guid.Empty, budget.Id);
        Assert.Equal(OwnerId, budget.OwnerId);
        Assert.Equal("Family", budget.Name);
        Assert.Equal("USD", budget.Currency);
        Assert.NotEqual(default, budget.CreatedAt);
    }

    [Fact]
    public void Create_NormalizesCurrencyToUppercase()
    {
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "Test",
            currency: "eur");
        Assert.Equal("EUR", budget.Currency);
    }

    [Fact]
    public void Create_TrimsName()
    {
        var budget = Budget.Create(
            ownerId: OwnerId,
            name: "  Family  ",
            currency: "USD");
        Assert.Equal("Family", budget.Name);
    }

    [Fact]
    public void CreatePersonal_HasDefaultNameAndCurrency()
    {
        var budget = Budget.CreatePersonal(OwnerId);

        Assert.Equal(Budget.DefaultPersonalName, budget.Name);
        Assert.Equal(Budget.DefaultCurrency, budget.Currency);
        Assert.Equal(OwnerId, budget.OwnerId);
    }

    [Fact]
    public void Create_WithEmptyOwnerId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Budget.Create(
            ownerId: Guid.Empty,
            name: "Test",
            currency: "USD"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyOrWhitespaceName_ThrowsArgumentException(string name)
    {
        Assert.Throws<ArgumentException>(() => Budget.Create(
            ownerId: OwnerId,
            name: name,
            currency: "USD"));
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithInvalidCurrency_ThrowsArgumentException(string currency)
    {
        Assert.Throws<ArgumentException>(() => Budget.Create(
            ownerId: OwnerId,
            name: "Test",
            currency: currency));
    }
}
