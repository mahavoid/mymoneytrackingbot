using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface IUserRepository
{
    Task<Option<User>> GetByTelegramUserId(
        long telegramUserId,
        CancellationToken ct = default);
    Task<User> Upsert(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default);

    Task SetDefaultCurrency(
        long telegramUserId,
        string currency,
        CancellationToken ct = default);
}
