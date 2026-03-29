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

    Task<IReadOnlyList<PurchaseDto>> DeletePurchaseByMessage(
        long telegramChatId,
        long referencedMessageId,
        long requestingTelegramUserId,
        bool isAdmin,
        CancellationToken ct = default);
}
