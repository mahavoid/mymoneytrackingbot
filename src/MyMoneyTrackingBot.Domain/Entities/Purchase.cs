using Optional;

namespace MyMoneyTrackingBot.Domain.Entities;

public sealed class Purchase
{
    public Guid Id { get; private set; }
    public Guid BudgetId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ChatId { get; private set; }
    public Guid CategoryId { get; private set; }
    public decimal Amount { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public Option<string> Comment { get; private set; }
    public long TelegramMessageId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Purchase() { }

    public static Purchase Create(
        Guid budgetId,
        Guid userId,
        Guid chatId,
        Guid categoryId,
        decimal amount,
        string label,
        Option<string> comment,
        long telegramMessageId)
    {
        if (budgetId == Guid.Empty)
            throw new ArgumentException(
                message: "Budget ID must not be empty.",
                paramName: nameof(budgetId));
        if (userId == Guid.Empty)
            throw new ArgumentException(
                message: "User ID must not be empty.",
                paramName: nameof(userId));
        if (chatId == Guid.Empty)
            throw new ArgumentException(
                message: "Chat ID must not be empty.",
                paramName: nameof(chatId));
        if (categoryId == Guid.Empty)
            throw new ArgumentException(
                message: "Category ID must not be empty.",
                paramName: nameof(categoryId));
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(amount),
                message: "Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(label))
            throw new ArgumentException(
                message: "Label must not be empty.",
                paramName: nameof(label));
        if (telegramMessageId <= 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(telegramMessageId),
                message: "Telegram message ID must be positive.");

        // Normalize: treat whitespace-only Some as None, trim non-empty values
        var normalizedComment = comment.Match(
            some: c => string.IsNullOrWhiteSpace(c) ? Option.None<string>() : c.Trim().Some(),
            none: () => Option.None<string>());

        return new Purchase
        {
            Id = Guid.NewGuid(),
            BudgetId = budgetId,
            UserId = userId,
            ChatId = chatId,
            CategoryId = categoryId,
            Amount = amount,
            Label = label.Trim(),
            Comment = normalizedComment,
            TelegramMessageId = telegramMessageId,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    internal static Purchase Reconstitute(
        Guid id,
        Guid budgetId,
        Guid userId,
        Guid chatId,
        Guid categoryId,
        decimal amount,
        string label,
        string? comment,
        long telegramMessageId,
        DateTimeOffset createdAt)
    {
        return new Purchase
        {
            Id = id,
            BudgetId = budgetId,
            UserId = userId,
            ChatId = chatId,
            CategoryId = categoryId,
            Amount = amount,
            Label = label,
            Comment = comment is not null
                ? comment.Some()
                : Option.None<string>(),
            TelegramMessageId = telegramMessageId,
            CreatedAt = createdAt
        };
    }
}
