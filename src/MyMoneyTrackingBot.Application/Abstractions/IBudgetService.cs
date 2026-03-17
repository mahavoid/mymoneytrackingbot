using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IBudgetService
{
    Task<BudgetDto> CreateBudgetAsync(
        long telegramUserId,
        string name,
        string currency,
        CancellationToken ct = default);

    Task<bool> AddMemberAsync(
        Guid budgetId,
        long invitedTelegramUserId,
        long requestingTelegramUserId,
        CancellationToken ct = default);

    Task<BudgetSummaryDto> GetBudgetSummaryAsync(
        Guid budgetId,
        long requestingTelegramUserId,
        Option<DateOnly> from,
        Option<DateOnly> to,
        CancellationToken ct = default);

    Task SetActiveBudgetForChatAsync(
        long telegramChatId,
        Guid budgetId,
        long requestingTelegramUserId,
        CancellationToken ct = default);
}
