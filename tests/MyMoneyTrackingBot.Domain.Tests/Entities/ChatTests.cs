using FluentAssertions;
using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class ChatTests
{
    [Fact]
    public void Create_PersonalChat_SetsAllProperties()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        chat.Id.Should().NotBe(Guid.Empty);
        chat.TelegramChatId.Should().Be(123456789L);
        chat.IsGroup.Should().BeFalse();
        chat.Title.Should().Be(Option.None<string>());
        chat.ActiveBudgetId.Should().Be(Option.None<Guid>());
    }

    [Fact]
    public void Create_GroupChat_SetsAllProperties()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: "Family Group".Some(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        chat.Id.Should().NotBe(Guid.Empty);
        chat.TelegramChatId.Should().Be(-1001234567890L);
        chat.IsGroup.Should().BeTrue();
        chat.Title.Should().Be("Family Group".Some());
        chat.ActiveBudgetId.Should().Be(Option.None<Guid>());
    }

    [Fact]
    public void Create_WithNoneTitle_SetsTitleToNone()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        chat.Title.Should().Be(Option.None<string>());
        chat.ActiveBudgetId.Should().Be(Option.None<Guid>());
    }

    [Fact]
    public void Create_WithSomeTitle_SetsTitleToSome()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: "Work Chat".Some(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        chat.Title.Should().Be("Work Chat".Some());
        chat.ActiveBudgetId.Should().Be(Option.None<Guid>());
    }

    [Fact]
    public void Create_WithZeroTelegramChatId_ThrowsArgumentOutOfRangeException()
    {
        // Act
        var act = () => Chat.Create(
            telegramChatId: 0L,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Create_WithNegativeChatId_Succeeds()
    {
        // Telegram group/supergroup chat IDs are negative
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        chat.TelegramChatId.Should().Be(-1001234567890L);
    }

    [Fact]
    public void Create_TwoChats_HaveDifferentIds()
    {
        // Act
        var a = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        var b = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Assert
        a.Id.Should().NotBe(b.Id);
    }
}
