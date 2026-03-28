namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record PurchaseResponse(
    Guid Id,
    Guid BudgetId,
    Guid UserId,
    Guid ChatId,
    Guid CategoryId,
    string CategoryName,
    decimal Amount,
    string Currency,
    string Label,
    string? Comment,
    decimal? OriginalAmount,
    string? OriginalCurrency,
    long TelegramMessageId,
    DateTimeOffset CreatedAt);
