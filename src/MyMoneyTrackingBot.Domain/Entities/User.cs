using Optional;

namespace MyMoneyTrackingBot.Domain.Entities;

public sealed class User
{
    public Guid Id { get; private set; }
    public long TelegramUserId { get; private set; }
    public Option<string> TelegramUsername { get; private set; }
    public Option<long> PersonalChatId { get; private set; }
    public Option<string> DefaultCurrency { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }

    public static User Create(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId)
    {
        if (telegramUserId <= 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(telegramUserId),
                message: "Telegram user ID must be positive.");

        return new User
        {
            Id = Guid.NewGuid(),
            TelegramUserId = telegramUserId,
            TelegramUsername = telegramUsername,
            PersonalChatId = personalChatId,
            DefaultCurrency = Option.None<string>(),
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    internal static User Reconstitute(
        Guid id,
        long telegramUserId,
        string? telegramUsername,
        long? personalChatId,
        DateTimeOffset createdAt,
        string? defaultCurrency = null)
    {
        return new User
        {
            Id = id,
            TelegramUserId = telegramUserId,
            TelegramUsername = telegramUsername is not null
                ? telegramUsername.Some()
                : Option.None<string>(),
            PersonalChatId = personalChatId.HasValue
                ? personalChatId.Value.Some()
                : Option.None<long>(),
            DefaultCurrency = defaultCurrency is not null
                ? defaultCurrency.Some()
                : Option.None<string>(),
            CreatedAt = createdAt
        };
    }

    /// <summary>
    /// Creates a stub record for a user who has been invited to a budget
    /// but has not yet sent the bot a message.
    /// </summary>
    public static User CreateStub(long telegramUserId)
    {
        if (telegramUserId <= 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(telegramUserId),
                message: "Telegram user ID must be positive.");

        return new User
        {
            Id = Guid.NewGuid(),
            TelegramUserId = telegramUserId,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
