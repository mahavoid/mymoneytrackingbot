namespace MyMoneyTrackingBot.Api.Models.Requests;

public sealed record EnsureUserRequest(
    long TelegramUserId,
    string? TelegramUsername,
    long? PersonalChatId);
