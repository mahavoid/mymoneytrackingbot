using FluentAssertions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Repositories;

public sealed class DapperChatRepositoryTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
    [Fact]
    public async Task Upsert_WhenNewChat_InsertsPrivateChatWithCorrectFields()
    {
        // Arrange
        var telegramChatId = NextId();

        // Act
        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IChatRepository>();

        var chat = await repo.Upsert(
            telegramChatId: telegramChatId,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        await ctx.UnitOfWork.Commit();

        // Assert
        chat.Id.Should().NotBe(Guid.Empty);
        chat.TelegramChatId.Should().Be(telegramChatId);
        chat.IsGroup.Should().BeFalse();
        chat.Title.HasValue.Should().BeFalse();
        chat.ActiveBudgetId.HasValue.Should().BeFalse();
    }

    [Fact]
    public async Task Upsert_WhenNewGroupChat_InsertsGroupChatWithTitle()
    {
        // Arrange
        var telegramChatId = NextId();

        // Act
        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IChatRepository>();

        var chat = await repo.Upsert(
            telegramChatId: telegramChatId,
            isGroup: true,
            title: "Family Budget".Some(),
            activeBudgetId: Option.None<Guid>());

        await ctx.UnitOfWork.Commit();

        // Assert
        chat.IsGroup.Should().BeTrue();
        chat.Title.HasValue.Should().BeTrue();
        chat.Title.ValueOr(string.Empty).Should().Be("Family Budget");
    }

    [Fact]
    public async Task Upsert_WhenCalledTwiceWithSameTelegramChatId_ReturnsSameInternalId()
    {
        // Arrange
        var telegramChatId = NextId();

        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IChatRepository>();

        // Act
        var first = await repo.Upsert(
            telegramChatId: telegramChatId,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        var second = await repo.Upsert(
            telegramChatId: telegramChatId,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        await ctx.UnitOfWork.Commit();

        // Assert
        second.Id.Should().Be(first.Id);
        second.TelegramChatId.Should().Be(telegramChatId);
    }

    [Fact]
    public async Task GetByTelegramChatId_WhenChatExists_ReturnsMatchingChat()
    {
        // Arrange
        var telegramChatId = NextId();

        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IChatRepository>();

        await repo.Upsert(
            telegramChatId: telegramChatId,
            isGroup: true,
            title: "Test Group".Some(),
            activeBudgetId: Option.None<Guid>());

        // Act
        var result = await repo.GetByTelegramChatId(telegramChatId: telegramChatId);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeTrue();
        var chat = result.Match(some: c => c, none: () => null!);
        chat.TelegramChatId.Should().Be(telegramChatId);
        chat.IsGroup.Should().BeTrue();
        chat.Title.ValueOr(string.Empty).Should().Be("Test Group");
    }

    [Fact]
    public async Task GetByTelegramChatId_WhenChatDoesNotExist_ReturnsNone()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IChatRepository>();

        var result = await repo.GetByTelegramChatId(telegramChatId: NextId());

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeFalse();
    }

    [Fact]
    public async Task SetActiveBudget_WhenCalled_UpdatesActiveBudgetOnChat()
    {
        // Arrange — create a user and budget as prerequisites
        await using var ctx = await this.BeginAsync();
        var userRepo = ctx.Resolve<IUserRepository>();
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var chatRepo = ctx.Resolve<IChatRepository>();

        var user = await userRepo.Upsert(
            telegramUserId: NextId(),
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        var budget = await budgetRepo.Create(
            budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));

        var chat = await chatRepo.Upsert(
            telegramChatId: NextId(),
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Act
        await chatRepo.SetActiveBudget(
            chatId: chat.Id,
            budgetId: budget.Id);

        var updated = await chatRepo.GetByTelegramChatId(telegramChatId: chat.TelegramChatId);

        await ctx.UnitOfWork.Commit();

        // Assert
        updated.HasValue.Should().BeTrue();
        var updatedChat = updated.Match(some: c => c, none: () => null!);
        updatedChat.ActiveBudgetId.HasValue.Should().BeTrue();
        updatedChat.ActiveBudgetId.ValueOr(Guid.Empty).Should().Be(budget.Id);
    }

    private static long nextId = 200_000_000L;
    private static long NextId() => Interlocked.Increment(ref nextId);
}
