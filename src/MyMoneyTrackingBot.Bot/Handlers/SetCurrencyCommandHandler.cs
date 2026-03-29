using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class SetCurrencyCommandHandler : CommandHandler
{
    private readonly ITelegramBotClient botClient;
    private readonly IApiClient apiClient;

    public SetCurrencyCommandHandler(
        ITelegramBotClient botClient,
        IApiClient apiClient)
    {
        this.botClient = botClient;
        this.apiClient = apiClient;
    }

    public override string CommandPrefix => "/setcurrency";

    public override async Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct)
    {
        var parts = message.Text!.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "Usage: /setcurrency <CODE> (e.g. /setcurrency RUB)",
                replyParameters: message.MessageId,
                cancellationToken: ct);

            return;
        }

        var currency = parts[1].ToUpperInvariant();

        try
        {
            await this.apiClient.SetUserDefaultCurrency(
                telegramUserId: from.Id,
                request: new SetUserDefaultCurrencyRequest(Currency: currency),
                ct: ct);

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: $"Default currency set to {currency}.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 422)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: $"Currency '{currency}' is not supported. Please use a valid 3-letter ISO code (e.g. RUB, USD, GBP).",
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 400)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "Invalid currency code. Please use a 3-letter uppercase ISO code (e.g. RUB, USD, GBP).",
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
    }
}
