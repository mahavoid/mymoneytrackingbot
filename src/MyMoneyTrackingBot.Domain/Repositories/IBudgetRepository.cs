using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface IBudgetRepository
{
    Task<Option<Budget>> GetById(
        Guid id,
        CancellationToken ct = default);
    Task<Option<Budget>> GetActiveBudgetForChat(
        Guid chatId,
        CancellationToken ct = default);
    Task<Option<Budget>> GetPersonalBudgetForUser(
        Guid userId,
        CancellationToken ct = default);
    Task<Budget> Create(
        Budget budget,
        CancellationToken ct = default);
    Task AddMember(
        BudgetMember member,
        CancellationToken ct = default);
    Task<IReadOnlyList<BudgetMember>> GetMembers(
        Guid budgetId,
        CancellationToken ct = default);
    Task<bool> IsMember(
        Guid budgetId,
        Guid userId,
        CancellationToken ct = default);

    Task<IReadOnlyList<Budget>> GetByUser(
        Guid userId,
        CancellationToken ct = default);
}
