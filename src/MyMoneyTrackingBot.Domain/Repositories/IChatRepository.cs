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
}
