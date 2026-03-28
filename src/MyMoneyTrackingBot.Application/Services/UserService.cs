using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.DTOs;
using MyMoneyTrackingBot.Application.Exceptions;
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

            return MapToDto(user);
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    public async Task<UserDto> SetDefaultCurrency(
        long telegramUserId,
        string currency,
        CancellationToken ct = default)
    {
        await this.unitOfWork.Begin(ct);
        try
        {
            var userOption = await this.userRepository.GetByTelegramUserId(
                telegramUserId: telegramUserId,
                ct: ct);

            userOption.Match(
                some: _ => { },
                none: () => throw new UserNotFoundException(telegramUserId));

            await this.userRepository.SetDefaultCurrency(
                telegramUserId: telegramUserId,
                currency: currency,
                ct: ct);

            var updatedUserOption = await this.userRepository.GetByTelegramUserId(
                telegramUserId: telegramUserId,
                ct: ct);

            var updatedUser = updatedUserOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(telegramUserId));

            await this.unitOfWork.Commit(ct);

            return MapToDto(updatedUser);
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    private static UserDto MapToDto(Domain.Entities.User user) =>
        new UserDto(
            Id: user.Id,
            TelegramUserId: user.TelegramUserId,
            TelegramUsername: user.TelegramUsername,
            PersonalChatId: user.PersonalChatId,
            DefaultCurrency: user.DefaultCurrency,
            CreatedAt: user.CreatedAt);
}
