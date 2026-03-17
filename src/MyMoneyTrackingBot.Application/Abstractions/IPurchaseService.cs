using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IPurchaseService
{
    Task<PurchaseDto> RecordPurchaseAsync(
        long telegramUserId,
        long telegramChatId,
        bool isGroup,
        Option<string> chatTitle,
        decimal amount,
        string label,
        Option<string> comment,
        long telegramMessageId,
        CancellationToken ct = default);

    Task<int> DeletePurchaseByMessageAsync(
        long telegramChatId,
        long referencedMessageId,
        long requestingTelegramUserId,
        CancellationToken ct = default);
}
