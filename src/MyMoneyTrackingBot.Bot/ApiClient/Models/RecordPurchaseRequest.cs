namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record RecordPurchaseRequest(
    long TelegramUserId,
    long TelegramChatId,
    bool IsGroup,
    string? ChatTitle,
    decimal Amount,
    string Label,
    string? Comment,
    long TelegramMessageId);
