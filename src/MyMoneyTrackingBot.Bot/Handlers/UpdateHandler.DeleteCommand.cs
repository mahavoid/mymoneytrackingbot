using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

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

        try
        {
            var result = await this.apiClient.DeletePurchaseByMessage(
                request: new DeletePurchaseByMessageRequest(
                    TelegramChatId: message.Chat.Id,
                    ReferencedMessageId: replyTo.MessageId,
                    RequestingTelegramUserId: from.Id,
                    IsAdmin: isAdmin),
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
                text: "⛔ You can only delete your own purchases.",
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
}
