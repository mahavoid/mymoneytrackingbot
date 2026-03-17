namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record BudgetResponse(
    Guid Id,
    string Name,
    Guid OwnerId,
    string Currency,
    DateTimeOffset CreatedAt);
