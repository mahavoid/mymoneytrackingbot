namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record DeletePurchaseByMessageRequest(
    long TelegramChatId,
    long ReferencedMessageId,
    long RequestingTelegramUserId,
    bool IsAdmin);
