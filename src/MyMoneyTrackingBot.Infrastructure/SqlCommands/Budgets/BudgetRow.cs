namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets;

internal sealed record BudgetRow(
    Guid Id,
    string Name,
    Guid OwnerId,
    string Currency,
    DateTimeOffset CreatedAt,
    bool IsPersonal);
