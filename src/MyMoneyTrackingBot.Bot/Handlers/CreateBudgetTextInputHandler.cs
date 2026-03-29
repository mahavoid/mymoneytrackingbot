using MyMoneyTrackingBot.Bot.Sessions;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class CreateBudgetTextInputHandler : CommandHandler
{
    private readonly ITelegramBotClient botClient;
    private readonly IBudgetCreationSessionStore sessionStore;

    public CreateBudgetTextInputHandler(
        ITelegramBotClient botClient,
        IBudgetCreationSessionStore sessionStore)
    {
        this.botClient = botClient;
        this.sessionStore = sessionStore;
    }

    // null = free-text fallback; only acts when an active session exists
    public override string? CommandPrefix => null;

    public override async Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct)
    {
        if (!this.sessionStore.TryGet(from.Id, message.Chat.Id, out var session))
            return;

        var text = message.Text!;

        if (session!.Step == CreateBudgetStep.AwaitingName)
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
                    InlineKeyboardButton.WithCallbackData(
                        text: "👤 Personal",
                        callbackData: CreateBudgetCommandHandler.PersonalCallback),
                    InlineKeyboardButton.WithCallbackData(
                        text: "👥 Group",
                        callbackData: CreateBudgetCommandHandler.GroupCallback)
                ]
            ]);

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "Is this a personal or group budget?",
                replyMarkup: keyboard,
                cancellationToken: ct);
        }
    }
}
