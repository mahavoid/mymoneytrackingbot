namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class ChatNotFoundException : Exception
{
    public long TelegramChatId { get; }

    public ChatNotFoundException(long telegramChatId)
        : base($"Chat with Telegram ID {telegramChatId} was not found.")
    {
        TelegramChatId = telegramChatId;
    }
}
