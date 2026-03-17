using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface IBudgetRepository
{
    Task<Option<Budget>> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);
    Task<Option<Budget>> GetActiveBudgetForChatAsync(
        Guid chatId,
        CancellationToken ct = default);
    Task<Option<Budget>> GetPersonalBudgetForUserAsync(
        Guid userId,
        CancellationToken ct = default);
    Task<Budget> CreateAsync(
        Budget budget,
        CancellationToken ct = default);
    Task AddMemberAsync(
        BudgetMember member,
        CancellationToken ct = default);
    Task<IReadOnlyList<BudgetMember>> GetMembersAsync(
        Guid budgetId,
        CancellationToken ct = default);
    Task<bool> IsMemberAsync(
        Guid budgetId,
        Guid userId,
        CancellationToken ct = default);
}
