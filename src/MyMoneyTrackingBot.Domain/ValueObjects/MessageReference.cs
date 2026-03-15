namespace MyMoneyTrackingBot.Domain.ValueObjects;

public sealed record MessageReference
{
    public long TelegramChatId { get; }
    public long TelegramMessageId { get; }

    public MessageReference(
        long telegramChatId,
        long telegramMessageId)
    {
        if (telegramChatId == 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(telegramChatId),
                message: "Telegram chat ID must not be zero.");
        if (telegramMessageId <= 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(telegramMessageId),
                message: "Telegram message ID must be positive.");

        TelegramChatId = telegramChatId;
        TelegramMessageId = telegramMessageId;
    }
}
