using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class ChatTests
{
    [Fact]
    public void Create_PersonalChat_SetsAllProperties()
    {
        var chat = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>());

        Assert.NotEqual(Guid.Empty, chat.Id);
        Assert.Equal(123456789L, chat.TelegramChatId);
        Assert.False(chat.IsGroup);
        Assert.Equal(Option.None<string>(), chat.Title);
    }

    [Fact]
    public void Create_GroupChat_SetsAllProperties()
    {
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: "Family Group".Some());

        Assert.NotEqual(Guid.Empty, chat.Id);
        Assert.Equal(-1001234567890L, chat.TelegramChatId);
        Assert.True(chat.IsGroup);
        Assert.Equal("Family Group".Some(), chat.Title);
    }

    [Fact]
    public void Create_WithNoneTitle_SetsTitleToNone()
    {
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: Option.None<string>());

        Assert.Equal(Option.None<string>(), chat.Title);
    }

    [Fact]
    public void Create_WithSomeTitle_SetsTitleToSome()
    {
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: "Work Chat".Some());

        Assert.Equal("Work Chat".Some(), chat.Title);
    }

    [Fact]
    public void Create_WithZeroTelegramChatId_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Chat.Create(
            telegramChatId: 0L,
            isGroup: false,
            title: Option.None<string>()));
    }

    [Fact]
    public void Create_WithNegativeChatId_Succeeds()
    {
        // Telegram group/supergroup chat IDs are negative
        var chat = Chat.Create(
            telegramChatId: -1001234567890L,
            isGroup: true,
            title: Option.None<string>());

        Assert.Equal(-1001234567890L, chat.TelegramChatId);
    }

    [Fact]
    public void Create_TwoChats_HaveDifferentIds()
    {
        var a = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>());

        var b = Chat.Create(
            telegramChatId: 123456789L,
            isGroup: false,
            title: Option.None<string>());

        Assert.NotEqual(a.Id, b.Id);
    }
}
