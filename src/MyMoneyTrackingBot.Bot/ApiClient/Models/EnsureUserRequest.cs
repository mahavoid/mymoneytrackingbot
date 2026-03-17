namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record EnsureUserRequest(
    long TelegramUserId,
    string? TelegramUsername,
    long? PersonalChatId);
