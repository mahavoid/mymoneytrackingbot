using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Repositories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetSystemCategories(
        CancellationToken ct = default);
    Task<IReadOnlyList<Category>> GetByBudget(
        Guid budgetId,
        CancellationToken ct = default);
    Task<Option<Category>> GetById(
        Guid id,
        CancellationToken ct = default);
}
