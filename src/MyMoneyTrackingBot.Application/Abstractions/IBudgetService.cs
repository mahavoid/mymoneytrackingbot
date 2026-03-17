using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IBudgetService
{
    Task<BudgetDto> CreateBudget(
        long telegramUserId,
        string name,
        string currency,
        CancellationToken ct = default);

    Task<bool> AddMember(
        Guid budgetId,
        long invitedTelegramUserId,
        long requestingTelegramUserId,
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
        CancellationToken ct = default);
}
