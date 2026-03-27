namespace MyMoneyTrackingBot.Api.Models.Requests;

public sealed record DeletePurchaseByMessageRequest(
    long TelegramChatId,
    long ReferencedMessageId,
    long RequestingTelegramUserId,
    bool IsAdmin);
