namespace MyMoneyTrackingBot.Api.Models.Requests;

public sealed record SetActiveBudgetRequest(
    Guid BudgetId,
    long RequestingTelegramUserId,
    bool IsGroup,
    string? Title);
