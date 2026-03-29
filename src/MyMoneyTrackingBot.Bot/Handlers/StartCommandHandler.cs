using Telegram.Bot;
using Telegram.Bot.Types;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class StartCommandHandler : CommandHandler
{
    private readonly ITelegramBotClient botClient;

    public StartCommandHandler(ITelegramBotClient botClient)
    {
        this.botClient = botClient;
    }

    public override string CommandPrefix => "/start";

    public override async Task HandleMessage(
        Message message,
        User from,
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

              Use /createbudget to set up a personal budget before recording purchases.
              """
            : """
              👋 Hi! Add me to your group and start recording shared expenses.

              To record a purchase, send:
                500 groceries

              To delete a purchase, reply to the original message with:
                /delete

              Use /createbudget to create a budget for this chat.
              Use /setbudget to switch which budget this chat records to.
              """;

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: replyText,
            cancellationToken: ct);
    }
}
