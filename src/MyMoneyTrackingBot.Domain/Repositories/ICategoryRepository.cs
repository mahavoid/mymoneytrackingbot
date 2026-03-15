using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetSystemCategoriesAsync(
        CancellationToken ct = default);
    Task<IReadOnlyList<Category>> GetByBudgetAsync(
        Guid budgetId,
        CancellationToken ct = default);
    Task<Option<Category>> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);
}
