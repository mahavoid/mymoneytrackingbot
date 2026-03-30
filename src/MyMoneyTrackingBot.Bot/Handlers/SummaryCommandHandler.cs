using System.Text;
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class SummaryCommandHandler : CommandHandler
{
    private const string CallbackPrefix = "summary:";

    private readonly ITelegramBotClient botClient;
    private readonly IApiClient apiClient;
    private readonly ILogger<SummaryCommandHandler> logger;

    public SummaryCommandHandler(
        ITelegramBotClient botClient,
        IApiClient apiClient,
        ILogger<SummaryCommandHandler> logger)
    {
        this.botClient = botClient;
        this.apiClient = apiClient;
        this.logger = logger;
    }

    public override string CommandPrefix => "/summary";

    public override bool CanHandleCallback(string callbackData) =>
        callbackData.StartsWith(CallbackPrefix, StringComparison.Ordinal);

    public override async Task HandleMessage(
        Message message,
        User from,
        bool isPrivate,
        CancellationToken ct)
    {
        var (fromDate, toDate) = ParseDateRange(message.Text!);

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
                text: "⚠️ You have no budgets yet. Use /createbudget to create one.",
                replyParameters: message.MessageId,
                cancellationToken: ct);
            return;
        }

        var keyboard = BuildBudgetSelectionKeyboard(
            budgets: budgets,
            fromDate: fromDate,
            toDate: toDate);

        var periodText = fromDate == toDate
            ? fromDate.ToString("MMM d, yyyy")
            : $"{fromDate:MMM d} – {toDate:MMM d, yyyy}";

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: $"Which budget would you like to see a summary for?\nPeriod: {periodText}",
            replyMarkup: keyboard,
            replyParameters: message.MessageId,
            cancellationToken: ct);
    }

    public override async Task HandleCallback(
        Message message,
        User from,
        string callbackData,
        CancellationToken ct)
    {
        var parts = callbackData.Split(separator: ':', count: 4);
        if (parts.Length != 4
            || !Guid.TryParse(parts[1], out var budgetId)
            || !DateOnly.TryParseExact(parts[2], "yyyy-MM-dd", out var fromDate)
            || !DateOnly.TryParseExact(parts[3], "yyyy-MM-dd", out var toDate))
            return;

        try
        {
            await this.botClient.DeleteMessage(
                chatId: message.Chat.Id,
                messageId: message.MessageId,
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            this.logger.LogWarning(
                exception: ex,
                message: "Failed to delete summary keyboard message {MessageId}",
                message.MessageId);
        }

        BudgetSummaryResponse summary;
        try
        {
            summary = await this.apiClient.GetBudgetSummary(
                budgetId: budgetId,
                requestingTelegramUserId: from.Id,
                from: fromDate,
                to: toDate,
                ct: ct);
        }
        catch (ApiException ex) when (ex.StatusCode == 403)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "⛔ You don't have access to that budget.",
                cancellationToken: ct);
            return;
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to get budget summary {BudgetId} for user {TelegramUserId}",
                budgetId,
                from.Id);

            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: "❌ Something went wrong. Please try again later.",
                cancellationToken: ct);
            return;
        }

        var periodText = fromDate == toDate
            ? fromDate.ToString("MMM d, yyyy")
            : $"{fromDate:MMM d} – {toDate:MMM d, yyyy}";

        if (summary.TotalAmount == 0)
        {
            await this.botClient.SendMessage(
                chatId: message.Chat.Id,
                text: $"No purchases recorded for {periodText}.",
                cancellationToken: ct);
            return;
        }

        await this.botClient.SendMessage(
            chatId: message.Chat.Id,
            text: FormatSummaryTable(
                summary: summary,
                periodText: periodText),
            parseMode: ParseMode.Html,
            cancellationToken: ct);
    }

    private static string FormatSummaryTable(BudgetSummaryResponse summary, string periodText)
    {
        var categories = summary.Categories
            .Where(c => c.TotalAmount > 0)
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

        const string nameHeader = "Category";
        const string amountHeader = "Amount";

        var nameWidth = Math.Max(nameHeader.Length, categories.Max(c => c.CategoryName.Length));
        var amountWidth = Math.Max(amountHeader.Length, categories.Max(c => FormatAmount(c.TotalAmount).Length));
        const int countWidth = 4;
        const int pctWidth = 4;

        var rowWidth = nameWidth + 2 + amountWidth + 2 + countWidth + 2 + pctWidth + 1;
        var separator = new string('─', rowWidth);

        var sb = new StringBuilder();
        sb.Append($"<b>📊 {periodText}</b>  ·  {summary.TotalAmount:N2} {summary.Currency}\n\n");
        sb.Append("<pre>");
        sb.Append($"{nameHeader.PadRight(nameWidth)}  {amountHeader.PadLeft(amountWidth)}  {"#".PadLeft(countWidth)}  {"%".PadLeft(pctWidth)}%\n");
        sb.Append(separator);
        sb.Append('\n');

        foreach (var cat in categories)
        {
            var pct = (int)Math.Round(cat.TotalAmount / summary.TotalAmount * 100);
            sb.Append($"{cat.CategoryName.PadRight(nameWidth)}  {FormatAmount(cat.TotalAmount).PadLeft(amountWidth)}  {cat.PurchaseCount.ToString().PadLeft(countWidth)}  {pct.ToString().PadLeft(pctWidth)}%\n");
        }

        sb.Append(separator);
        sb.Append('\n');

        var totalCount = categories.Sum(c => c.PurchaseCount);
        sb.Append($"{"Total".PadRight(nameWidth)}  {FormatAmount(summary.TotalAmount).PadLeft(amountWidth)}  {totalCount.ToString().PadLeft(countWidth)}  {"100".PadLeft(pctWidth)}%\n");
        sb.Append("</pre>");

        return sb.ToString();
    }

    private static string FormatAmount(decimal amount) => amount.ToString("N2");

    private static (DateOnly From, DateOnly To) ParseDateRange(string text)
    {
        var afterCommand = text.Length > "/summary".Length
            ? text["/summary".Length..].Trim()
            : string.Empty;

        if (afterCommand.StartsWith('@'))
        {
            var spaceIndex = afterCommand.IndexOf(' ');
            afterCommand = spaceIndex >= 0 ? afterCommand[(spaceIndex + 1)..].Trim() : string.Empty;
        }

        if (!string.IsNullOrEmpty(afterCommand)
            && DateOnly.TryParseExact(afterCommand, "yyyy-MM", out var yearMonth))
        {
            var from = new DateOnly(yearMonth.Year, yearMonth.Month, 1);
            return (from, from.AddMonths(1).AddDays(-1));
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var defaultFrom = new DateOnly(today.Year, today.Month, 1);
        return (defaultFrom, defaultFrom.AddMonths(1).AddDays(-1));
    }

    private static InlineKeyboardMarkup BuildBudgetSelectionKeyboard(
        IReadOnlyList<BudgetResponse> budgets,
        DateOnly fromDate,
        DateOnly toDate)
    {
        var buttons = budgets
            .Select(b => new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    text: $"{b.Name} ({b.Currency})",
                    callbackData: $"{CallbackPrefix}{b.Id}:{fromDate:yyyy-MM-dd}:{toDate:yyyy-MM-dd}")
            })
            .ToArray();

        return new InlineKeyboardMarkup(buttons);
    }
}
