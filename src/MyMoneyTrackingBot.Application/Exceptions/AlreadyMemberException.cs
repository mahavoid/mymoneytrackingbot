namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class AlreadyMemberException : Exception
{
    public Guid BudgetId { get; }
    public long TelegramUserId { get; }

    public AlreadyMemberException(Guid budgetId, long telegramUserId)
        : base($"User {telegramUserId} is already a member of budget {budgetId}.")
    {
        BudgetId = budgetId;
        TelegramUserId = telegramUserId;
    }
}
