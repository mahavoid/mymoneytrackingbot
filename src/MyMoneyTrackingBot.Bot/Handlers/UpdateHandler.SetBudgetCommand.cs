using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed partial class UpdateHandler
{
    private async Task HandleSetBudget(
        Message message,
        User from,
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
                text: "⚠️ You have no budgets yet. Record a purchase first.",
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

        if (!data.StartsWith(SetBudgetCallbackPrefix, StringComparison.Ordinal))
            return;

        var budgetIdStr = data[SetBudgetCallbackPrefix.Length..];
        if (!Guid.TryParse(budgetIdStr, out var budgetId))
            return;

        await this.HandleSetBudgetCallback(
            message: message,
            from: from,
            budgetId: budgetId,
            ct: ct);
    }

    private async Task HandleSetBudgetCallback(
        Message message,
        User from,
        Guid budgetId,
        CancellationToken ct)
    {
        try
        {
            await this.apiClient.SetActiveBudget(
                telegramChatId: message.Chat.Id,
                request: new SetActiveBudgetRequest(
                    BudgetId: budgetId,
                    RequestingTelegramUserId: from.Id),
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

    private static InlineKeyboardMarkup BuildBudgetSelectionKeyboard(IReadOnlyList<BudgetResponse> budgets)
    {
        var buttons = budgets
            .Select(b => new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    text: $"{b.Name} ({b.Currency})",
                    callbackData: $"{SetBudgetCallbackPrefix}{b.Id}")
            })
            .ToArray();

        return new InlineKeyboardMarkup(buttons);
    }
}
