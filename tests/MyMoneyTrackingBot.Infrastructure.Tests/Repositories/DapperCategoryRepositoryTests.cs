using FluentAssertions;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Repositories;

public sealed class DapperCategoryRepositoryTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
    [Fact]
    public async Task GetSystemCategories_ReturnsOnlySystemCategoriesWithNoBudgetAssociation()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var categories = await ctx.Resolve<ICategoryRepository>().GetSystemCategories();

        await ctx.UnitOfWork.Commit();

        // Assert — verifies the WHERE is_system = true AND budget_id IS NULL filter
        categories.Should().OnlyContain(c => c.IsSystem);
        categories.Should().OnlyContain(c => !c.BudgetId.HasValue);
        categories.Should().OnlyContain(c => c.Id != Guid.Empty);
        categories.Should().OnlyContain(c => !string.IsNullOrWhiteSpace(c.Name));
    }

    [Fact]
    public async Task GetSystemCategories_ReturnsOrderedByName()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var categories = await ctx.Resolve<ICategoryRepository>().GetSystemCategories();

        await ctx.UnitOfWork.Commit();

        // Assert — SQL orders by name
        var names = categories.Select(c => c.Name).ToList();
        names.Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task GetById_WhenCategoryHasKeywords_DeserializesKeywordsFromJsonb()
    {
        // Arrange — find a seeded category that has keywords stored as JSONB and verify the mapping
        await using var ctx = await this.BeginAsync();
        var categoryRepo = ctx.Resolve<ICategoryRepository>();
        var systemCategories = await categoryRepo.GetSystemCategories();
        var withKeywords = systemCategories.First(c => c.Keywords.Count > 0);

        // Act
        var result = await categoryRepo.GetById(id: withKeywords.Id);

        await ctx.UnitOfWork.Commit();

        // Assert — Keywords is a properly deserialized IReadOnlyList<string>, not null
        result.HasValue.Should().BeTrue();
        var category = result.Match(some: c => c, none: () => null!);
        category.Keywords.Should().NotBeNull();
        category.Keywords.Should().BeEquivalentTo(withKeywords.Keywords);
    }

    [Fact]
    public async Task GetById_WhenCategoryExists_ReturnsCategory()
    {
        // Arrange — load a seeded system category and look it up by ID
        await using var ctx = await this.BeginAsync();
        var categoryRepo = ctx.Resolve<ICategoryRepository>();
        var systemCategories = await categoryRepo.GetSystemCategories();
        var expected = systemCategories[0];

        // Act
        var result = await categoryRepo.GetById(id: expected.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeTrue();
        var category = result.Match(some: c => c, none: () => null!);
        category.Id.Should().Be(expected.Id);
        category.Name.Should().Be(expected.Name);
        category.IsSystem.Should().BeTrue();
    }

    [Fact]
    public async Task GetById_WhenCategoryDoesNotExist_ReturnsNone()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var result = await ctx.Resolve<ICategoryRepository>().GetById(id: Guid.NewGuid());

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeFalse();
    }

    [Fact]
    public async Task GetByBudget_WhenNoBudgetSpecificCategoriesExist_ReturnsEmptyList()
    {
        // Arrange — no custom categories seeded for any budget
        await using var ctx = await this.BeginAsync();

        // Act
        var results = await ctx.Resolve<ICategoryRepository>().GetByBudget(budgetId: Guid.NewGuid());

        await ctx.UnitOfWork.Commit();

        // Assert
        results.Should().BeEmpty();
    }
}
