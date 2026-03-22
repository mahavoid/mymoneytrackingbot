using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface IChatRepository
{
    Task<Chat> Upsert(
        long telegramChatId,
        bool isGroup,
        Option<string> title,
        Option<Guid> activeBudgetId,
        CancellationToken ct = default);
    Task<Option<Chat>> GetByTelegramChatId(
        long telegramChatId,
        CancellationToken ct = default);
    Task SetActiveBudget(
        Guid chatId,
        Guid budgetId,
        CancellationToken ct = default);
}
