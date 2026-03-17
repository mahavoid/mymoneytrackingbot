using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface IChatRepository
{
    Task<Chat> UpsertAsync(
        long telegramChatId,
        bool isGroup,
        Option<string> title,
        CancellationToken ct = default);
    Task<Option<Chat>> GetByTelegramChatIdAsync(
        long telegramChatId,
        CancellationToken ct = default);
    Task SetActiveBudgetAsync(
        Guid chatId,
        Guid budgetId,
        CancellationToken ct = default);
}
