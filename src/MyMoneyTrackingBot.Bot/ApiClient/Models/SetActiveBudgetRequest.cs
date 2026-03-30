namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record SetActiveBudgetRequest(
    Guid BudgetId,
    long RequestingTelegramUserId,
    bool IsGroup,
    string? Title);
