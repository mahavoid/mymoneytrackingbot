namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class GroupChatNoBudgetException : Exception
{
    public long TelegramChatId { get; }

    public GroupChatNoBudgetException(long telegramChatId)
        : base($"Group chat {telegramChatId} has no active budget assigned.")
    {
        TelegramChatId = telegramChatId;
    }
}
