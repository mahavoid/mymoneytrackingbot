using FluentAssertions;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Services;

public sealed class KeywordCategorizationServiceTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
    [Theory]
    [InlineData("инструменты", "Жильё / Ремонт и обслуживание")]
    [InlineData("углеводы", "Питание / Продукты / Сладости")]
    [InlineData("кофе", "Питание / Продукты / Питание вне дома")]
    [InlineData("проезд", "Транспорт / Другой транспорт")]
    public async Task CategorizePurchase_WhenLabelMatchesKeywordFromMigration008_ReturnsExpectedCategory(
        string label,
        string expectedCategoryName)
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var service = ctx.Resolve<IPurchaseCategorizationService>();

        // Act
        var category = await service.CategorizePurchase(label: label);

        await ctx.UnitOfWork.Commit();

        // Assert
        category.Name.Should().Be(expectedCategoryName);
    }

    [Fact]
    public async Task CategorizePurchase_WhenLabelMatchesKnownKeyword_ReturnsExpectedCategory()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var service = ctx.Resolve<IPurchaseCategorizationService>();

        // Act
        var category = await service.CategorizePurchase(label: "такси");

        await ctx.UnitOfWork.Commit();

        // Assert
        category.Name.Should().Be("Транспорт / Такси");
    }

    [Fact]
    public async Task CategorizePurchase_WhenLabelHasDifferentCase_MatchesCaseInsensitively()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var service = ctx.Resolve<IPurchaseCategorizationService>();

        // Act
        var category = await service.CategorizePurchase(label: "ТАкСИ");

        await ctx.UnitOfWork.Commit();

        // Assert
        category.Name.Should().Be("Транспорт / Такси");
    }

    [Fact]
    public async Task CategorizePurchase_WhenLabelHasSmallTypo_StillFindsClosestKeyword()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var service = ctx.Resolve<IPurchaseCategorizationService>();

        // Act
        var category = await service.CategorizePurchase(label: "аптка");

        await ctx.UnitOfWork.Commit();

        // Assert
        category.Name.Should().Be("Медицина / Медикаменты");
    }

    [Fact]
    public async Task CategorizePurchase_WhenNoKeywordMatches_ReturnsFallbackCategory()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var service = ctx.Resolve<IPurchaseCategorizationService>();

        // Act
        var category = await service.CategorizePurchase(label: "криптовалюта");

        await ctx.UnitOfWork.Commit();

        // Assert
        category.Name.Should().Be("Не указано");
    }
}
