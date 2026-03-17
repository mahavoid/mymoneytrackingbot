using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.DTOs;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Application.Services;

internal sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserDto> EnsureUserExists(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default)
    {
        await _unitOfWork.Begin(ct);
        try
        {
            var user = await _userRepository.Upsert(
                telegramUserId: telegramUserId,
                telegramUsername: telegramUsername,
                personalChatId: personalChatId,
                ct: ct);

            await _unitOfWork.Commit(ct);

            return new UserDto(
                Id: user.Id,
                TelegramUserId: user.TelegramUserId,
                TelegramUsername: user.TelegramUsername,
                PersonalChatId: user.PersonalChatId,
                CreatedAt: user.CreatedAt);
        }
        catch
        {
            await _unitOfWork.Rollback(ct);
            throw;
        }
    }
}
