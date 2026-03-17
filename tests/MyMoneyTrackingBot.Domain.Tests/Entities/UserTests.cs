using FluentAssertions;
using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class UserTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        // Act
        var user = User.Create(
            telegramUserId: 123456789L,
            telegramUsername: "john_doe".Some(),
            personalChatId: 987654321L.Some());

        // Assert
        user.Id.Should().NotBe(Guid.Empty);
        user.TelegramUserId.Should().Be(123456789L);
        user.TelegramUsername.Should().Be("john_doe".Some());
        user.PersonalChatId.Should().Be(987654321L.Some());
        user.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public void Create_WithNoneUsernameAndNoPersonalChat_Succeeds()
    {
        // Act
        var user = User.Create(
            telegramUserId: 123456789L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        // Assert
        user.TelegramUsername.Should().Be(Option.None<string>());
        user.PersonalChatId.Should().Be(Option.None<long>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public void Create_WithNonPositiveTelegramUserId_ThrowsArgumentOutOfRangeException(long telegramUserId)
    {
        // Act
        var act = () => User.Create(
            telegramUserId: telegramUserId,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void CreateStub_SetsOnlyTelegramUserIdAndCreatedAt()
    {
        // Act
        var user = User.CreateStub(123456789L);

        // Assert
        user.Id.Should().NotBe(Guid.Empty);
        user.TelegramUserId.Should().Be(123456789L);
        user.TelegramUsername.Should().Be(Option.None<string>());
        user.PersonalChatId.Should().Be(Option.None<long>());
        user.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public void CreateStub_WithNonPositiveTelegramUserId_ThrowsArgumentOutOfRangeException()
    {
        // Act
        var act = () => User.CreateStub(0L);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
