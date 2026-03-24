using FluentAssertions;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Repositories;

public sealed class DapperUserRepositoryTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
    [Fact]
    public async Task Upsert_WhenNewUser_InsertsUserWithCorrectFields()
    {
        // Arrange
        var telegramUserId = NextId();

        // Act
        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IUserRepository>();

        var user = await repo.Upsert(
            telegramUserId: telegramUserId,
            telegramUsername: "alice".Some(),
            personalChatId: 101L.Some());

        await ctx.UnitOfWork.Commit();

        // Assert
        user.Id.Should().NotBe(Guid.Empty);
        user.TelegramUserId.Should().Be(telegramUserId);
        user.TelegramUsername.HasValue.Should().BeTrue();
        user.TelegramUsername.ValueOr(string.Empty).Should().Be("alice");
        user.PersonalChatId.HasValue.Should().BeTrue();
        user.PersonalChatId.ValueOr(0L).Should().Be(101L);
        user.CreatedAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-1));
        user.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task Upsert_WhenCalledTwiceWithSameTelegramUserId_ReturnsSameInternalId()
    {
        // Arrange
        var telegramUserId = NextId();

        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IUserRepository>();

        // Act
        var first = await repo.Upsert(
            telegramUserId: telegramUserId,
            telegramUsername: "alice".Some(),
            personalChatId: Option.None<long>());

        var second = await repo.Upsert(
            telegramUserId: telegramUserId,
            telegramUsername: "alice_v2".Some(),
            personalChatId: Option.None<long>());

        await ctx.UnitOfWork.Commit();

        // Assert
        second.Id.Should().Be(first.Id);
        second.TelegramUserId.Should().Be(telegramUserId);
    }

    [Fact]
    public async Task Upsert_WhenSecondCallHasNullUsername_PreservesExistingUsername()
    {
        // Arrange
        var telegramUserId = NextId();

        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IUserRepository>();

        await repo.Upsert(
            telegramUserId: telegramUserId,
            telegramUsername: "original".Some(),
            personalChatId: Option.None<long>());

        // Act — second upsert with no username (COALESCE should keep original)
        var second = await repo.Upsert(
            telegramUserId: telegramUserId,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        await ctx.UnitOfWork.Commit();

        // Assert
        second.TelegramUsername.HasValue.Should().BeTrue();
        second.TelegramUsername.ValueOr(string.Empty).Should().Be("original");
    }

    [Fact]
    public async Task GetByTelegramUserId_WhenUserExists_ReturnsMatchingUser()
    {
        // Arrange
        var telegramUserId = NextId();

        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IUserRepository>();

        await repo.Upsert(
            telegramUserId: telegramUserId,
            telegramUsername: "bob".Some(),
            personalChatId: Option.None<long>());

        // Act
        var result = await repo.GetByTelegramUserId(telegramUserId: telegramUserId);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeTrue();
        var user = result.Match(some: u => u, none: () => null!);
        user.TelegramUserId.Should().Be(telegramUserId);
        user.TelegramUsername.ValueOr(string.Empty).Should().Be("bob");
    }

    [Fact]
    public async Task GetByTelegramUserId_WhenUserDoesNotExist_ReturnsNone()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var repo = ctx.Resolve<IUserRepository>();

        var result = await repo.GetByTelegramUserId(telegramUserId: NextId());

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeFalse();
    }

    private static long nextId = 100_000_000L;
    private static long NextId() => Interlocked.Increment(ref nextId);
}
