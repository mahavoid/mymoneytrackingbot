namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Users;

internal sealed record UserRow(
    Guid Id,
    long TelegramUserId,
    string? TelegramUsername,
    long? PersonalChatId,
    DateTimeOffset CreatedAt);
