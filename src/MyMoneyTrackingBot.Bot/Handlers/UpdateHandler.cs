using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.MessageParsing;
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

    private readonly IApiClient apiClient;
    private readonly ITelegramBotClient botClient;
    private readonly RegexMessageParser parser;
    private readonly ILogger<UpdateHandler> logger;

    public UpdateHandler(
        IApiClient apiClient,
        ITelegramBotClient botClient,
        RegexMessageParser parser,
        ILogger<UpdateHandler> logger)
    {
        this.apiClient = apiClient;
        this.botClient = botClient;
        this.parser = parser;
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
        else if (!text.StartsWith('/'))
        {
            await this.HandlePurchases(
                message: message,
                from: from,
                text: text,
                isPrivate: isPrivate,
                ct: ct);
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
}
