using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IBudgetService
{
    Task<BudgetDto> CreateBudget(
        long telegramUserId,
        string name,
        string currency,
        bool isPersonal,
        CancellationToken ct = default);

    Task<BudgetSummaryDto> GetBudgetSummary(
        Guid budgetId,
        long requestingTelegramUserId,
        Option<DateOnly> from,
        Option<DateOnly> to,
        CancellationToken ct = default);

    Task SetActiveBudgetForChat(
        long telegramChatId,
        Guid budgetId,
        long requestingTelegramUserId,
        bool isGroup,
        Option<string> title,
        CancellationToken ct = default);

    Task<IReadOnlyList<BudgetDto>> GetBudgetsForUser(
        long telegramUserId,
        CancellationToken ct = default);
}
