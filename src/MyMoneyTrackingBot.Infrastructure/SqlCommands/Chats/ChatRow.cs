namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats;

internal sealed record ChatRow(
    Guid Id,
    long TelegramChatId,
    bool IsGroup,
    string? Title,
    Guid? ActiveBudgetId);
