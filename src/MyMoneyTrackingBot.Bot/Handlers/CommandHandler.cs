using Telegram.Bot.Types;

namespace MyMoneyTrackingBot.Bot.Handlers;

public abstract class CommandHandler
{
    // Slash command this handler owns (e.g. "/start").
    // null = free-text fallback, evaluated for all non-command messages in registration order.
    public virtual string? CommandPrefix => null;

    // Called when text matches CommandPrefix, or for every message when CommandPrefix is null.
    public virtual Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct) => Task.CompletedTask;

    // Override to participate in callback query routing.
    public virtual bool CanHandleCallback(string callbackData) => false;

    // Called when CanHandleCallback returns true.
    public virtual Task HandleCallback(
        Message message,
        User from,
        string callbackData,
        CancellationToken ct) => Task.CompletedTask;
}
