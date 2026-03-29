using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.Sessions;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class CreateBudgetCommandHandler : CommandHandler
{
    internal const string PersonalCallback = "createbudgetpersonal";
    internal const string GroupCallback = "createbudgetgroup";
    internal const string ConfirmCallback = "createbudgetconfirm";
    internal const string CancelCallback = "createbudgetcancel";

    private readonly ITelegramBotClient botClient;
    private readonly IApiClient apiClient;
    private readonly IBudgetCreationSessionStore sessionStore;
    private readonly ILogger<CreateBudgetCommandHandler> logger;

    public CreateBudgetCommandHandler(
        ITelegramBotClient botClient,
        IApiClient apiClient,
        IBudgetCreationSessionStore sessionStore,
        ILogger<CreateBudgetCommandHandler> logger)
    {
        this.botClient = botClient;
        this.apiClient = apiClient;
        this.sessionStore = sessionStore;
        this.logger = logger;
    }

    public override string CommandPrefix => "/createbudget";

    public override bool CanHandleCallback(string callbackData) =>
        callbackData == PersonalCallback
        || callbackData == GroupCallback
        || callbackData == ConfirmCallback
        || callbackData == CancelCallback;

    public override async Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct)
    {
        this.sessionStore.Set(
            userId: from.Id,
            chatId: message.Chat.Id,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingName,
                Name: null,
                Currency: null,
                IsPersonal: null));

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: "What should I call this budget? (max 100 characters)",
            cancellationToken: ct);
    }

    public override async Task HandleCallback(
        Message message,
        User from,
        string callbackData,
        CancellationToken ct)
    {
        if (callbackData == PersonalCallback || callbackData == GroupCallback)
        {
            await this.HandleTypeSelected(
                message: message,
                from: from,
                isPersonal: callbackData == PersonalCallback,
                ct: ct);
        }
        else if (callbackData == ConfirmCallback)
        {
            await this.HandleConfirm(
                message: message,
                from: from,
                ct: ct);
        }
        else if (callbackData == CancelCallback)
        {
            this.sessionStore.Remove(from.Id, message.Chat.Id);

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "Budget creation cancelled.",
                cancellationToken: ct);
        }
    }

    private async Task HandleTypeSelected(
        Message message,
        User from,
        bool isPersonal,
        CancellationToken ct)
    {
        if (!this.sessionStore.TryGet(from.Id, message.Chat.Id, out var session))
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "Session expired. Use /createbudget to start again.",
                cancellationToken: ct);
            return;
        }

        var updatedSession = session! with { IsPersonal = isPersonal };
        this.sessionStore.Set(
            userId: from.Id,
            chatId: message.Chat.Id,
            session: updatedSession);

        var budgetTypeLabel = isPersonal ? "personal" : "group";
        var keyboard = new InlineKeyboardMarkup(
        [
            [
                InlineKeyboardButton.WithCallbackData(text: "✅ Create", callbackData: ConfirmCallback),
                InlineKeyboardButton.WithCallbackData(text: "❌ Cancel", callbackData: CancelCallback)
            ]
        ]);

        await this.botClient.EditMessageText(
            chatId: message.Chat.Id,
            messageId: message.MessageId,
            text: $"Create \"{updatedSession.Name}\" ({updatedSession.Currency}) as a {budgetTypeLabel} budget?",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task HandleConfirm(
        Message message,
        User from,
        CancellationToken ct)
    {
        if (!this.sessionStore.TryGet(from.Id, message.Chat.Id, out var session))
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "Session expired. Use /createbudget to start again.",
                cancellationToken: ct);
            return;
        }

        this.sessionStore.Remove(from.Id, message.Chat.Id);

        try
        {
            var budget = await this.apiClient.CreateBudget(
                request: new CreateBudgetRequest(
                    TelegramUserId: from.Id,
                    Name: session!.Name!,
                    Currency: session.Currency!,
                    IsPersonal: session.IsPersonal!.Value),
                ct: ct);

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: $"✅ Budget \"{budget.Name}\" ({budget.Currency}) created. Use /setbudget to make it active in a chat.",
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 400)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⚠️ Invalid budget details. Please try /createbudget again.",
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⚠️ User not found. Please send /start first.",
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to create budget for user {TelegramUserId} in chat {ChatId}",
                from.Id,
                message.Chat.Id);

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "❌ Something went wrong. Please try again later.",
                cancellationToken: ct);
        }
    }
}
