namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record AddBudgetMemberRequest(
    long RequestingTelegramUserId,
    long InvitedTelegramUserId);
