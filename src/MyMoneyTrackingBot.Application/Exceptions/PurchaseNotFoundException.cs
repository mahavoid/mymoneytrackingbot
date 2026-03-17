namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class PurchaseNotFoundException : Exception
{
    public PurchaseNotFoundException(long telegramChatId, long telegramMessageId)
        : base($"No purchase found for message {telegramMessageId} in chat {telegramChatId}.")
    {
    }
}
