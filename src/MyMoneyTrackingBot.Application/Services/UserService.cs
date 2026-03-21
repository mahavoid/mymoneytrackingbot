using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.DTOs;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Application.Services;

internal sealed class UserService : IUserService
{
    private readonly IUserRepository userRepository;
    private readonly IUnitOfWork unitOfWork;

    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        this.userRepository = userRepository;
        this.unitOfWork = unitOfWork;
    }

    public async Task<UserDto> EnsureUserExists(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default)
    {
        await this.unitOfWork.Begin(ct);
        try
        {
            var user = await this.userRepository.Upsert(
                telegramUserId: telegramUserId,
                telegramUsername: telegramUsername,
                personalChatId: personalChatId,
                ct: ct);

            await this.unitOfWork.Commit(ct);

            return new UserDto(
                Id: user.Id,
                TelegramUserId: user.TelegramUserId,
                TelegramUsername: user.TelegramUsername,
                PersonalChatId: user.PersonalChatId,
                CreatedAt: user.CreatedAt);
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }
}
