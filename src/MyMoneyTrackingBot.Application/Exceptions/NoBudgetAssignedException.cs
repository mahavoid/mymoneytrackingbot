namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class NoBudgetAssignedException : Exception
{
    public long TelegramChatId { get; }

    public NoBudgetAssignedException(long telegramChatId)
        : base($"Chat {telegramChatId} has no active budget assigned.")
    {
        this.TelegramChatId = telegramChatId;
    }
}
