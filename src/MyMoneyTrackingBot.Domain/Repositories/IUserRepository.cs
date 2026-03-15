using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface IUserRepository
{
    Task<Option<User>> GetByTelegramUserIdAsync(
        long telegramUserId,
        CancellationToken ct = default);
    Task<User> UpsertAsync(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default);
}
