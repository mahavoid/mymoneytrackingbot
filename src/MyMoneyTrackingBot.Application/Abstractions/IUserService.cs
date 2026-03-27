using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IUserService
{
    Task<UserDto> EnsureUserExists(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default);

    Task<UserDto> SetDefaultCurrency(
        long telegramUserId,
        string currency,
        CancellationToken ct = default);
}
