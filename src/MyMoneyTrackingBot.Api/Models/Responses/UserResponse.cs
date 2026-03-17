using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Api.Models.Responses;

public sealed record UserResponse(
    Guid Id,
    long TelegramUserId,
    string? TelegramUsername,
    long? PersonalChatId,
    DateTimeOffset CreatedAt)
{
    public static UserResponse From(UserDto dto) =>
        new(
            Id: dto.Id,
            TelegramUserId: dto.TelegramUserId,
            TelegramUsername: dto.TelegramUsername.Match(
                some: v => (string?)v,
                none: () => null),
            PersonalChatId: dto.PersonalChatId.Match(
                some: v => (long?)v,
                none: () => null),
            CreatedAt: dto.CreatedAt);
}
