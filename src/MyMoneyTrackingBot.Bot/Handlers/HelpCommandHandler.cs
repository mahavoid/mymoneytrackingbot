using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class HelpCommandHandler : CommandHandler
{
    private readonly ITelegramBotClient botClient;

    public HelpCommandHandler(ITelegramBotClient botClient)
    {
        this.botClient = botClient;
    }

    public override string CommandPrefix => "/help";

    public override async Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct)
    {
        var replyText = isPrivate
            ? """
              📖 Here's what I can do:

              *Recording purchases*
              Send a message in the format: `amount label`
                `500 groceries`
                `12.50 coffee`
                `1000 RUB rent`

              You can use a math expression as the amount — prefix it with `=`:
                `=500-150 RUB еда`
                `=698/2 такси`
                `=128+300+150+150 продукты`

              You can record several at once — one per line:
                `500 groceries`
                `12.50 coffee`
                `85 phone bill # march invoice`

              Lines starting with `#` are ignored (useful for notes).

              *Commands*

              /help — Show this help message

              /createbudget — Create a new personal or group budget. You'll be walked through naming it, choosing a currency, and setting its type.

              /setbudget — Switch which budget your purchases are recorded to. Choose from a list of your budgets.

              /setcurrency `<CODE>` — Set your default currency for purchases.
              Example: `/setcurrency USD`
              The code must be a 3-letter ISO currency code (e.g. USD, EUR, GBP, RUB).

              /delete — Delete a purchase. Reply to the original purchase message with /delete and confirm.

              /chart — Show a spending pie chart for the current month.
              Add a month to view a specific month: `/chart 2026-01`

              /start — Show the welcome message.
              """
            : """
              📖 Here's what I can do:

              *Recording purchases*
              Send a message in the format: `amount label`
                `500 groceries`
                `12.50 coffee`
                `1000 RUB rent`

              You can use a math expression as the amount — prefix it with `=`:
                `=500-150 RUB еда`
                `=698/2 такси`
                `=128+300+150+150 продукты`

              Lines starting with `#` are ignored (useful for notes):
                `# expenses from today`

              *Commands*

              /help — Show this help message

              /createbudget — Create a new budget for this group chat. You'll be walked through naming it, choosing a currency, and setting its type.

              /setbudget — Switch which budget this chat records purchases to.

              /setcurrency `<CODE>` — Set your personal default currency.
              Example: `/setcurrency EUR`

              /delete — Delete a purchase. Reply to the original purchase message with /delete and confirm.

              /chart — Show a spending pie chart for the current month.
              Add a month to view a specific month: `/chart 2026-01`

              /start — Show the welcome message.
              """;

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: replyText,
            parseMode: ParseMode.Markdown,
            cancellationToken: ct);
    }
}
