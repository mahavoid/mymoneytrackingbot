using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class SetBudgetCommandHandler : CommandHandler
{
    private const string CallbackPrefix = "setbudget:";

    private readonly ITelegramBotClient botClient;
    private readonly IApiClient apiClient;
    private readonly ILogger<SetBudgetCommandHandler> logger;

    public SetBudgetCommandHandler(
        ITelegramBotClient botClient,
        IApiClient apiClient,
        ILogger<SetBudgetCommandHandler> logger)
    {
        this.botClient = botClient;
        this.apiClient = apiClient;
        this.logger = logger;
    }

    public override string CommandPrefix => "/setbudget";

    public override bool CanHandleCallback(string callbackData) =>
        callbackData.StartsWith(CallbackPrefix, StringComparison.Ordinal);

    public override async Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct)
    {
        IReadOnlyList<BudgetResponse> budgets;
        try
        {
            budgets = await this.apiClient.GetUserBudgets(
                telegramUserId: from.Id,
                ct: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to fetch budgets for user {TelegramUserId}",
                from.Id);

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "❌ Something went wrong. Please try again later.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
            return;
        }

        if (budgets.Count == 0)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "⚠️ You have no budgets yet. Use /createbudget to create one.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
            return;
        }

        var keyboard = BuildBudgetSelectionKeyboard(budgets: budgets);

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: "Which budget should be active for this chat?",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    public override async Task HandleCallback(
        Message message,
        User from,
        string callbackData,
        CancellationToken ct)
    {
        var budgetIdStr = callbackData[CallbackPrefix.Length..];
        if (!Guid.TryParse(budgetIdStr, out var budgetId))
            return;

        try
        {
            await this.apiClient.SetActiveBudget(
                telegramChatId: message.Chat.Id,
                request: new SetActiveBudgetRequest(
                    BudgetId: budgetId,
                    RequestingTelegramUserId: from.Id,
                    IsGroup: message.Chat.Type != ChatType.Private,
                    Title: message.Chat.Title),
                ct: ct);

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "✅ Active budget updated for this chat.",
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 403)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⛔ You don't have access to that budget.",
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⚠️ Budget not found.",
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 422)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⚠️ This budget type doesn't match the chat type.",
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to set active budget {BudgetId} for chat {ChatId}",
                budgetId,
                message.Chat.Id);

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "❌ Something went wrong. Please try again later.",
                cancellationToken: ct);
        }
    }

    private InlineKeyboardMarkup BuildBudgetSelectionKeyboard(IReadOnlyList<BudgetResponse> budgets)
    {
        var buttons = budgets
            .Select(b => new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    text: $"{b.Name} ({b.Currency})",
                    callbackData: $"{CallbackPrefix}{b.Id}")
            })
            .ToArray();

        return new InlineKeyboardMarkup(buttons);
    }
}
