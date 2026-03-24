using FluentAssertions;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Services;

public sealed class KeywordCategorizationServiceTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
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