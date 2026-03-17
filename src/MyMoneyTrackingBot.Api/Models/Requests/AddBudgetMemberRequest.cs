namespace MyMoneyTrackingBot.Api.Models.Requests;

public sealed record AddBudgetMemberRequest(
    long RequestingTelegramUserId,
    long InvitedTelegramUserId);
