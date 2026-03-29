using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.Sessions;
using Serilog.Context;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class UpdateHandler
{
    private readonly IReadOnlyList<CommandHandler> handlers;
    private readonly IApiClient apiClient;
    private readonly ITelegramBotClient botClient;
    private readonly IBudgetCreationSessionStore sessionStore;
    private readonly ILogger<UpdateHandler> logger;

    public UpdateHandler(
        IReadOnlyList<CommandHandler> handlers,
        IApiClient apiClient,
        ITelegramBotClient botClient,
        IBudgetCreationSessionStore sessionStore,
        ILogger<UpdateHandler> logger)
    {
        this.handlers = handlers;
        this.apiClient = apiClient;
        this.botClient = botClient;
        this.sessionStore = sessionStore;
        this.logger = logger;
    }

    public async Task Handle(
        Update update,
        CancellationToken ct)
    {
        if (update.CallbackQuery is { } callbackQuery)
        {
            await this.HandleCallbackQuery(
                callbackQuery: callbackQuery,
                ct: ct);
            return;
        }

        if (update.Message is not { } message)
            return;

        if (message.From is not { } from)
            return;

        using var telegramUserIdProp = LogContext.PushProperty("TelegramUserId", from.Id);
        using var chatIdProp = LogContext.PushProperty("ChatId", message.Chat.Id);

        var isPrivate = message.Chat.Type == ChatType.Private;

        await this.EnsureUser(
            from: from,
            chatId: message.Chat.Id,
            isPrivate: isPrivate,
            ct: ct);

        if (message.Text is not { } text)
            return;

        if (text.StartsWith('/'))
        {
            var handler = this.handlers.FirstOrDefault(h =>
                h.CommandPrefix is not null &&
                text.StartsWith(h.CommandPrefix, StringComparison.OrdinalIgnoreCase));

            if (handler is not null)
                await handler.HandleMessage(
                    message: message,
                    from: from,
                    isPrivate: isPrivate,
                    ct: ct);
            else
                this.sessionStore.Remove(from.Id, message.Chat.Id);

            return;
        }

        foreach (var handler in this.handlers.Where(h => h.CommandPrefix is null))
            await handler.HandleMessage(
                message: message,
                from: from,
                isPrivate: isPrivate,
                ct: ct);
    }

    private async Task EnsureUser(
        User from,
        long chatId,
        bool isPrivate,
        CancellationToken ct)
    {
        try
        {
            await this.apiClient.EnsureUser(
                request: new EnsureUserRequest(
                    TelegramUserId: from.Id,
                    TelegramUsername: from.Username,
                    PersonalChatId: isPrivate ? chatId : null),
                ct: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogWarning(
                exception: ex,
                message: "Failed to ensure user {TelegramUserId}",
                from.Id);
        }
    }

    private async Task HandleCallbackQuery(
        CallbackQuery callbackQuery,
        CancellationToken ct)
    {
        var data = callbackQuery.Data ?? string.Empty;
        var message = callbackQuery.Message;
        var from = callbackQuery.From;

        await this.botClient.AnswerCallbackQuery(
            callbackQueryId: callbackQuery.Id,
            cancellationToken: ct);

        if (message is null)
            return;

        var handler = this.handlers.FirstOrDefault(h => h.CanHandleCallback(data));
        if (handler is not null)
            await handler.HandleCallback(
                message: message,
                from: from,
                callbackData: data,
                ct: ct);
    }
}
