namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record CreateBudgetRequest(
    long TelegramUserId,
    string Name,
    string Currency,
    bool IsPersonal);
