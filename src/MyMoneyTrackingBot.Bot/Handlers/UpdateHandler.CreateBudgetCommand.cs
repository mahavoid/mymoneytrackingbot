using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.Sessions;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed partial class UpdateHandler
{
    private async Task HandleCreateBudget(
        Message message,
        User from,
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

    private async Task HandleCreateBudgetTextInput(
        Message message,
        User from,
        string text,
        CreateBudgetSession session,
        CancellationToken ct)
    {
        if (session.Step == CreateBudgetStep.AwaitingName)
        {
            var name = text.Trim();
            if (name.Length == 0 || name.Length > 100)
            {
                await this.botClient.SendMessage(
                    chatId: message.Chat.Id,
                    text: "⚠️ Budget name must be between 1 and 100 characters. Please try again:",
                    cancellationToken: ct);
                return;
            }

            this.sessionStore.Set(
                userId: from.Id,
                chatId: message.Chat.Id,
                session: session with { Step = CreateBudgetStep.AwaitingCurrency, Name = name });

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "Got it. What currency? Enter a 3-letter code (e.g. EUR, USD, GBP):",
                cancellationToken: ct);
        }
        else
        {
            var currency = text.Trim().ToUpperInvariant();
            if (currency.Length != 3 || !currency.All(char.IsAsciiLetter))
            {
                await this.botClient.SendMessage(
                    chatId: message.Chat.Id,
                    text: "⚠️ Currency must be a 3-letter ISO 4217 code (e.g. EUR, USD, GBP). Please try again:",
                    cancellationToken: ct);
                return;
            }

            this.sessionStore.Set(
                userId: from.Id,
                chatId: message.Chat.Id,
                session: session with { Step = CreateBudgetStep.AwaitingType, Currency = currency });

            var keyboard = new InlineKeyboardMarkup(
            [
                [
                    InlineKeyboardButton.WithCallbackData(text: "👤 Personal", callbackData: CreateBudgetPersonalCallback),
                    InlineKeyboardButton.WithCallbackData(text: "👥 Group", callbackData: CreateBudgetGroupCallback)
                ]
            ]);

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "Is this a personal or group budget?",
                replyMarkup: keyboard,
                cancellationToken: ct);
        }
    }

    private async Task HandleCreateBudgetTypeCallback(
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
                InlineKeyboardButton.WithCallbackData(text: "✅ Create", callbackData: CreateBudgetConfirmCallback),
                InlineKeyboardButton.WithCallbackData(text: "❌ Cancel", callbackData: CreateBudgetCancelCallback)
            ]
        ]);

        await this.botClient.EditMessageText(
            chatId: message.Chat.Id,
            messageId: message.MessageId,
            text: $"Create \"{updatedSession.Name}\" ({updatedSession.Currency}) as a {budgetTypeLabel} budget?",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task HandleCreateBudgetConfirmCallback(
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

    private async Task HandleCreateBudgetCancelCallback(
        Message message,
        User from,
        CancellationToken ct)
    {
        this.sessionStore.Remove(from.Id, message.Chat.Id);

        await this.botClient.EditMessageText(
            chatId: message.Chat.Id,
            messageId: message.MessageId,
            text: "Budget creation cancelled.",
            cancellationToken: ct);
    }
}
