using Optional;

namespace MyMoneyTrackingBot.Domain.Entities;

public sealed class Chat
{
    public Guid Id { get; private set; }
    public long TelegramChatId { get; private set; }
    public bool IsGroup { get; private set; }
    public Option<string> Title { get; private set; }

    private Chat() { }

    public static Chat Create(
        long telegramChatId,
        bool isGroup,
        Option<string> title)
    {
        if (telegramChatId == 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(telegramChatId),
                message: "Telegram chat ID must not be zero.");

        return new Chat
        {
            Id = Guid.NewGuid(),
            TelegramChatId = telegramChatId,
            IsGroup = isGroup,
            Title = title
        };
    }

    internal static Chat Reconstitute(
        Guid id,
        long telegramChatId,
        bool isGroup,
        string? title)
    {
        return new Chat
        {
            Id = id,
            TelegramChatId = telegramChatId,
            IsGroup = isGroup,
            Title = title is not null
                ? title.Some()
                : Option.None<string>()
        };
    }
}
