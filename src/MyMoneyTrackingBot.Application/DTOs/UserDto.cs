using System.Diagnostics.CodeAnalysis;
using Optional;

namespace MyMoneyTrackingBot.Application.DTOs;

[ExcludeFromCodeCoverage]
public sealed record UserDto(
    Guid Id,
    long TelegramUserId,
    Option<string> TelegramUsername,
    Option<long> PersonalChatId,
    Option<string> DefaultCurrency,
    DateTimeOffset CreatedAt);
