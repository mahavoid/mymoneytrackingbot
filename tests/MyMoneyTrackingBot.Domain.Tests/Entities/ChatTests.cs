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
            title: Option.None<string>());

        // Assert
        chat.Id.Should().NotBe(Guid.Empty);
        chat.TelegramChatId.Should().Be(123456789L);
        chat.IsGroup.Should().BeFalse();
        chat.Title.Should().Be(Option.None<string>());
    }

    [Fact]
    public void Create_GroupChat_SetsAllProperties()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: "Family Group".Some());

        // Assert
        chat.Id.Should().NotBe(Guid.Empty);
        chat.TelegramChatId.Should().Be(-1001234567890L);
        chat.IsGroup.Should().BeTrue();
        chat.Title.Should().Be("Family Group".Some());
    }

    [Fact]
    public void Create_WithNoneTitle_SetsTitleToNone()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: Option.None<string>());

        // Assert
        chat.Title.Should().Be(Option.None<string>());
    }

    [Fact]
    public void Create_WithSomeTitle_SetsTitleToSome()
    {
        // Act
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: "Work Chat".Some());

        // Assert
        chat.Title.Should().Be("Work Chat".Some());
    }

    [Fact]
    public void Create_WithZeroTelegramChatId_ThrowsArgumentOutOfRangeException()
    {
        // Act
        var act = () => Chat.Create(
            telegramChatId: 0L,
            isGroup: false,
            title: Option.None<string>());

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
            title: Option.None<string>());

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
            title: Option.None<string>());

        var b = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>());

        // Assert
        a.Id.Should().NotBe(b.Id);
    }
}
