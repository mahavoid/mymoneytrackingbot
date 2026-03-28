using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IPurchaseService
{
    Task<PurchaseDto> RecordPurchase(
        long telegramUserId,
        long telegramChatId,
        bool isGroup,
        Option<string> chatTitle,
        decimal amount,
        string label,
        Option<string> comment,
        Option<string> currency,
        long telegramMessageId,
        CancellationToken ct = default);

    Task<int> DeletePurchaseByMessage(
        long telegramChatId,
        long referencedMessageId,
        long requestingTelegramUserId,
        bool isAdmin,
        CancellationToken ct = default);
}
