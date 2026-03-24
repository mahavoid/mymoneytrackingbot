using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.MessageParsing;
using Serilog.Context;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class UpdateHandler
{
    private const string StartCommand = "/start";
    private const string DeleteCommand = "/delete";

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

    private async Task HandleStart(
        Message message,
        bool isPrivate,
        CancellationToken ct)
    {
        var replyText = isPrivate
            ? """
              👋 Hello! I'm MyMoneyTrackingBot.

              To record a purchase, send a message like:
                500 groceries
                12.50 coffee
                1000 rent

              You can record several at once by putting each on its own line:
                500 groceries
                12.50 coffee
                85 phone bill # march invoice

              Lines starting with # are ignored (useful for notes in group chats):
                # expenses from today

              To delete a purchase, reply to the original message with:
                /delete

              Your personal budget is created automatically on your first purchase.
              """
            : """
              👋 Hi! Add me to your group and start recording shared expenses.

              To record a purchase, send:
                500 groceries

              To delete a purchase, reply to the original message with:
                /delete
              """;

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: replyText,
            cancellationToken: ct);
    }

    private async Task HandleDelete(
        Message message,
        User from,
        CancellationToken ct)
    {
        if (message.ReplyToMessage is not { } replyTo)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "⚠️ Please reply to the purchase message you want to delete.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
            return;
        }

        try
        {
            var result = await this.apiClient.DeletePurchaseByMessage(
                request: new DeletePurchaseByMessageRequest(
                    TelegramChatId: message.Chat.Id,
                    ReferencedMessageId: replyTo.MessageId,
                    RequestingTelegramUserId: from.Id),
                ct: ct);

            var replyText = result.DeletedCount == 1
                ? "🗑 Purchase deleted."
                : $"🗑 {result.DeletedCount} purchases deleted.";

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: replyText,
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 403)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "⛔ You don't have permission to delete those purchases.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "⚠️ No purchases found for that message.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to delete purchase for message {MessageId} in chat {ChatId}",
                replyTo.MessageId,
                message.Chat.Id);

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "❌ Something went wrong. Please try again later.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
        }
    }

    private async Task HandlePurchases(
        Message message,
        User from,
        string text,
        bool isPrivate,
        CancellationToken ct)
    {
        var lines = this.parser.Parse(text);

        if (lines.Count == 0)
            return;

        var confirmations = new List<string>(lines.Count);

        foreach (var line in lines)
        {
            try
            {
                var purchase = await this.apiClient.RecordPurchase(
                    request: new RecordPurchaseRequest(
                        TelegramUserId: from.Id,
                        TelegramChatId: message.Chat.Id,
                        IsGroup: !isPrivate,
                        ChatTitle: isPrivate ? null : message.Chat.Title,
                        Amount: line.Amount,
                        Label: line.Label,
                        Comment: line.Comment,
                        TelegramMessageId: message.MessageId),
                    ct: ct);

                var confirmation = BuildConfirmationLine(purchase);
                confirmations.Add(confirmation);
            }
            catch (ApiException ex) when (ex.StatusCode == 422)
            {
                return;
            }
            catch (Exception ex)
            {
                this.logger.LogError(
                    exception: ex,
                    message: "Failed to record purchase '{Label}' for user {TelegramUserId}",
                    line.Label,
                    from.Id);

                confirmations.Add($"❌ Failed to record: {line.Label}");
            }
        }

        if (confirmations.Count == 0)
            return;

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: string.Join('\n', confirmations),
            replyParameters: message.MessageId,
            cancellationToken: ct);
    }

    private static string BuildConfirmationLine(PurchaseResponse purchase)
    {
        var line = $"✅ {purchase.Amount:F2} — {purchase.Label} ({purchase.CategoryName})";

        if (!string.IsNullOrWhiteSpace(purchase.Comment))
            line += $" · {purchase.Comment}";

        return line;
    }
}
