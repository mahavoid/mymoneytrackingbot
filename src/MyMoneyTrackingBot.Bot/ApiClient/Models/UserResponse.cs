namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record UserResponse(
    Guid Id,
    long TelegramUserId,
    string? TelegramUsername,
    long? PersonalChatId,
    DateTimeOffset CreatedAt);
