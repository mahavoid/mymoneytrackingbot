namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets;

internal sealed record BudgetMemberRow(
    Guid BudgetId,
    Guid UserId,
    string Role,
    DateTimeOffset JoinedAt);
