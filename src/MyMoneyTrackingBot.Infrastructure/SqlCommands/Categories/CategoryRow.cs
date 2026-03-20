namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories;

internal sealed record CategoryRow(
    Guid Id,
    Guid? BudgetId,
    string Name,
    string Keywords,
    bool IsSystem,
    DateTimeOffset CreatedAt);
