namespace MyMoneyTrackingBot.Domain.Repositories;

using Entities;
using ValueObjects;

public interface IPurchaseRepository
{
    Task<Purchase> Create(
        Purchase purchase,
        CancellationToken ct = default);
    Task<IReadOnlyList<Purchase>> GetByMessageReference(
        MessageReference reference,
        CancellationToken ct = default);
    Task<int> DeleteByMessageReference(
        MessageReference reference,
        CancellationToken ct = default);
    Task<IReadOnlyList<Purchase>> GetByBudget(
        Guid budgetId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default);

    /// <summary>Deletes a purchase by its internal ID. Returns false if not found.</summary>
    Task<bool> Delete(
        Guid id,
        CancellationToken ct = default);
}
