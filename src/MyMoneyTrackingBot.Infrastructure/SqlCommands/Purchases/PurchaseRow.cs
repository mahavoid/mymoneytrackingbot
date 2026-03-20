namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases;

internal sealed record PurchaseRow(
    Guid Id,
    Guid BudgetId,
    Guid UserId,
    Guid ChatId,
    Guid CategoryId,
    decimal Amount,
    string Label,
    string? Comment,
    long TelegramMessageId,
    DateTimeOffset CreatedAt);
