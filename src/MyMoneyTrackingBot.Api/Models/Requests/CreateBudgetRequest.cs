namespace MyMoneyTrackingBot.Api.Models.Requests;

public sealed record CreateBudgetRequest(
    long TelegramUserId,
    string Name,
    string Currency,
    bool IsPersonal);
