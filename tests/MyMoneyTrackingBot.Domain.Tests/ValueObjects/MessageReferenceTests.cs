namespace MyMoneyTrackingBot.Domain.Tests.ValueObjects;

using MyMoneyTrackingBot.Domain.ValueObjects;

public class MessageReferenceTests
{
    [Fact]
    public void SameChatIdAndMessageId_AreEqual()
    {
        var a = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        var b = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        Assert.Equal(a, b);
    }

    [Fact]
    public void DifferentChatId_AreNotEqual()
    {
        var a = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        var b = new MessageReference(
            telegramChatId: 999L,
            telegramMessageId: 42L);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void DifferentMessageId_AreNotEqual()
    {
        var a = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        var b = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 99L);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void ZeroChatId_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MessageReference(
            telegramChatId: 0L,
            telegramMessageId: 42L));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveMessageId_ThrowsArgumentOutOfRangeException(long messageId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: messageId));
    }

    [Fact]
    public void NegativeChatId_IsValid()
    {
        // Telegram group/supergroup chat IDs are negative
        var reference = new MessageReference(
            telegramChatId: -1001234567890L,
            telegramMessageId: 42L);
        Assert.Equal(-1001234567890L, reference.TelegramChatId);
    }

    [Fact]
    public void Constructor_SetsProperties()
    {
        var reference = new MessageReference(
            telegramChatId: 123L,
            telegramMessageId: 456L);
        Assert.Equal(123L, reference.TelegramChatId);
        Assert.Equal(456L, reference.TelegramMessageId);
    }
}
