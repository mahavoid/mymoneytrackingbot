using FluentAssertions;
using MyMoneyTrackingBot.Domain.ValueObjects;

namespace MyMoneyTrackingBot.Domain.Tests.ValueObjects;

public class MessageReferenceTests
{
    [Fact]
    public void SameChatIdAndMessageId_AreEqual()
    {
        // Arrange
        var a = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        var b = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);

        // Assert
        a.Should().Be(b);
    }

    [Fact]
    public void DifferentChatId_AreNotEqual()
    {
        // Arrange
        var a = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        var b = new MessageReference(
            telegramChatId: 999L,
            telegramMessageId: 42L);

        // Assert
        a.Should().NotBe(b);
    }

    [Fact]
    public void DifferentMessageId_AreNotEqual()
    {
        // Arrange
        var a = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 42L);
        var b = new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: 99L);

        // Assert
        a.Should().NotBe(b);
    }

    [Fact]
    public void ZeroChatId_ThrowsArgumentOutOfRangeException()
    {
        // Act
        var act = () => new MessageReference(
            telegramChatId: 0L,
            telegramMessageId: 42L);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveMessageId_ThrowsArgumentOutOfRangeException(long messageId)
    {
        // Act
        var act = () => new MessageReference(
            telegramChatId: 100L,
            telegramMessageId: messageId);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void NegativeChatId_IsValid()
    {
        // Telegram group/supergroup chat IDs are negative
        // Act
        var reference = new MessageReference(
            telegramChatId: -1001234567890L,
            telegramMessageId: 42L);

        // Assert
        reference.TelegramChatId.Should().Be(-1001234567890L);
    }

    [Fact]
    public void Constructor_SetsProperties()
    {
        // Act
        var reference = new MessageReference(
            telegramChatId: 123L,
            telegramMessageId: 456L);

        // Assert
        reference.TelegramChatId.Should().Be(123L);
        reference.TelegramMessageId.Should().Be(456L);
    }
}
