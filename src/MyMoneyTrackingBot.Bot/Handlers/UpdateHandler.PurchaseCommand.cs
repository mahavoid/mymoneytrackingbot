using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed partial class UpdateHandler
{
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
                        Currency: line.Currency,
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
        var amountPart = purchase.OriginalAmount is not null && purchase.OriginalCurrency is not null
            ? $"{purchase.OriginalAmount.Value:F2} {purchase.OriginalCurrency} ({purchase.Amount:F2} {purchase.Currency})"
            : $"{purchase.Amount:F2} {purchase.Currency}";

        var line = $"✅ {amountPart} — {purchase.Label} ({purchase.CategoryName})";

        if (!string.IsNullOrWhiteSpace(purchase.Comment))
            line += $" · {purchase.Comment}";

        return line;
    }
}
