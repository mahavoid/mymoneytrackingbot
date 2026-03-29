using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.MessageParsing;
using MyMoneyTrackingBot.Bot.Sessions;
using Serilog.Context;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed partial class UpdateHandler
{
    private const string StartCommand = "/start";
    private const string DeleteCommand = "/delete";
    private const string SetBudgetCommand = "/setbudget";
    private const string SetBudgetCallbackPrefix = "setbudget:";
    private const string SetCurrencyCommand = "/setcurrency";
    private const string CreateBudgetCommand = "/createbudget";
    private const string CreateBudgetPersonalCallback = "createbudgetpersonal";
    private const string CreateBudgetGroupCallback = "createbudgetgroup";
    private const string CreateBudgetConfirmCallback = "createbudgetconfirm";
    private const string CreateBudgetCancelCallback = "createbudgetcancel";
    private const string DeleteConfirmCallbackPrefix = "deleteconfirm:";
    private const string DeleteCancelCallback = "deletecancel";

    private readonly IApiClient apiClient;
    private readonly ITelegramBotClient botClient;
    private readonly RegexMessageParser parser;
    private readonly IBudgetCreationSessionStore sessionStore;
    private readonly ILogger<UpdateHandler> logger;

    public UpdateHandler(
        IApiClient apiClient,
        ITelegramBotClient botClient,
        RegexMessageParser parser,
        IBudgetCreationSessionStore sessionStore,
        ILogger<UpdateHandler> logger)
    {
        this.apiClient = apiClient;
        this.botClient = botClient;
        this.parser = parser;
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

        if (text.StartsWith(StartCommand, StringComparison.OrdinalIgnoreCase))
        {
            await this.HandleStart(
                message: message,
                isPrivate: isPrivate,
                ct: ct);
        }
        else if (text.StartsWith(DeleteCommand, StringComparison.OrdinalIgnoreCase))
        {
            await this.HandleDelete(
                message: message,
                from: from,
                isPrivate: isPrivate,
                ct: ct);
        }
        else if (text.StartsWith(SetBudgetCommand, StringComparison.OrdinalIgnoreCase))
        {
            await this.HandleSetBudget(
                message: message,
                from: from,
                ct: ct);
        }
        else if (text.StartsWith(SetCurrencyCommand, StringComparison.OrdinalIgnoreCase))
        {
            await this.HandleSetCurrency(
                message: message,
                from: from,
                text: text,
                ct: ct);
        }
        else if (text.StartsWith(CreateBudgetCommand, StringComparison.OrdinalIgnoreCase))
        {
            await this.HandleCreateBudget(
                message: message,
                from: from,
                ct: ct);
        }
        else if (text.StartsWith('/'))
        {
            this.sessionStore.Remove(from.Id, message.Chat.Id);
        }
        else
        {
            if (this.sessionStore.TryGet(from.Id, message.Chat.Id, out var session))
            {
                await this.HandleCreateBudgetTextInput(
                    message: message,
                    from: from,
                    text: text,
                    session: session!,
                    ct: ct);
            }
            else
            {
                await this.HandlePurchases(
                    message: message,
                    from: from,
                    text: text,
                    isPrivate: isPrivate,
                    ct: ct);
            }
        }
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

        if (data.StartsWith(SetBudgetCallbackPrefix, StringComparison.Ordinal))
        {
            var budgetIdStr = data[SetBudgetCallbackPrefix.Length..];
            if (!Guid.TryParse(budgetIdStr, out var budgetId))
                return;

            await this.HandleSetBudgetCallback(
                message: message,
                from: from,
                budgetId: budgetId,
                ct: ct);
        }
        else if (data.StartsWith(DeleteConfirmCallbackPrefix, StringComparison.Ordinal))
        {
            var parts = data[DeleteConfirmCallbackPrefix.Length..].Split(':');
            if (parts.Length != 3
                || !long.TryParse(parts[0], out var referencedMessageId)
                || !long.TryParse(parts[1], out var requestingUserId)
                || !int.TryParse(parts[2], out var isAdminInt))
                return;

            await this.HandleDeleteConfirmCallback(
                message: message,
                referencedMessageId: referencedMessageId,
                requestingUserId: requestingUserId,
                isAdmin: isAdminInt == 1,
                ct: ct);
        }
        else if (data == DeleteCancelCallback)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "Deletion cancelled.",
                cancellationToken: ct);
        }
        else if (data == CreateBudgetPersonalCallback)
        {
            await this.HandleCreateBudgetTypeCallback(
                message: message,
                from: from,
                isPersonal: true,
                ct: ct);
        }
        else if (data == CreateBudgetGroupCallback)
        {
            await this.HandleCreateBudgetTypeCallback(
                message: message,
                from: from,
                isPersonal: false,
                ct: ct);
        }
        else if (data == CreateBudgetConfirmCallback)
        {
            await this.HandleCreateBudgetConfirmCallback(
                message: message,
                from: from,
                ct: ct);
        }
        else if (data == CreateBudgetCancelCallback)
        {
            await this.HandleCreateBudgetCancelCallback(
                message: message,
                from: from,
                ct: ct);
        }
    }
}
