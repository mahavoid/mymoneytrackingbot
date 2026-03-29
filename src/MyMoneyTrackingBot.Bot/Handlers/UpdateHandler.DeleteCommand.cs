using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed partial class UpdateHandler
{
    private async Task HandleDelete(
        Message message,
        User from,
        bool isPrivate,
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

        var isAdmin = false;
        if (!isPrivate)
        {
            try
            {
                var chatMember = await this.botClient.GetChatMember(
                    chatId: message.Chat.Id,
                    userId: from.Id,
                    cancellationToken: ct);

                isAdmin = chatMember.Status is ChatMemberStatus.Administrator
                    or ChatMemberStatus.Creator;
            }
            catch (Exception ex)
            {
                this.logger.LogWarning(
                    exception: ex,
                    message: "Could not check admin status for user {TelegramUserId} in chat {ChatId}",
                    from.Id,
                    message.Chat.Id);
            }
        }

        var isAdminFlag = isAdmin ? "1" : "0";
        var keyboard = new InlineKeyboardMarkup(
        [
            [
                InlineKeyboardButton.WithCallbackData(
                    text: "Yes, delete",
                    callbackData: $"{DeleteConfirmCallbackPrefix}{replyTo.MessageId}:{from.Id}:{isAdminFlag}"),
                InlineKeyboardButton.WithCallbackData(
                    text: "Cancel",
                    callbackData: DeleteCancelCallback)
            ]
        ]);

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: "🗑 Are you sure you want to delete this purchase?",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private static string BuildDeletionLine(PurchaseResponse purchase)
    {
        var amountPart = purchase.OriginalAmount is not null && purchase.OriginalCurrency is not null
            ? $"{purchase.OriginalAmount.Value:F2} {purchase.OriginalCurrency} ({purchase.Amount:F2} {purchase.Currency})"
            : $"{purchase.Amount:F2} {purchase.Currency}";

        var line = $"🗑 {amountPart} — {purchase.Label} ({purchase.CategoryName})";

        if (!string.IsNullOrWhiteSpace(purchase.Comment))
            line += $" · {purchase.Comment}";

        return line;
    }

    private async Task HandleDeleteConfirmCallback(
        Message message,
        long referencedMessageId,
        long requestingUserId,
        bool isAdmin,
        CancellationToken ct)
    {
        try
        {
            var result = await this.apiClient.DeletePurchaseByMessage(
                request: new DeletePurchaseByMessageRequest(
                    TelegramChatId: message.Chat.Id,
                    ReferencedMessageId: referencedMessageId,
                    RequestingTelegramUserId: requestingUserId,
                    IsAdmin: isAdmin),
                ct: ct);

            var replyText = result.DeletedCount == 1
                ? "🗑 Purchase deleted."
                : $"🗑 {result.DeletedCount} purchases deleted.";

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: replyText,
                cancellationToken: ct);

            var lines = result.DeletedPurchases.Select(BuildDeletionLine).ToList();
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: string.Join('\n', lines),
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 403)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⛔ You can only delete your own purchases.",
                cancellationToken: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "⚠️ No purchases found for that message.",
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to delete purchase for message {MessageId} in chat {ChatId}",
                referencedMessageId,
                message.Chat.Id);

            await this.botClient.EditMessageText(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                text: "❌ Something went wrong. Please try again later.",
                cancellationToken: ct);
        }
    }
}
