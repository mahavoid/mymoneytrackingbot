namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class UserNotFoundException : Exception
{
    public long TelegramUserId { get; }

    public UserNotFoundException(long telegramUserId)
        : base($"User with Telegram ID {telegramUserId} was not found.")
    {
        TelegramUserId = telegramUserId;
    }
}
