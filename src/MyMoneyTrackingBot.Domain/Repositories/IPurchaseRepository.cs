namespace MyMoneyTrackingBot.Domain.Repositories;

using Entities;
using ValueObjects;

public interface IPurchaseRepository
{
    Task<Purchase> CreateAsync(
        Purchase purchase,
        CancellationToken ct = default);
    Task<IReadOnlyList<Purchase>> GetByMessageReferenceAsync(
        MessageReference reference,
        CancellationToken ct = default);
    Task<int> DeleteByMessageReferenceAsync(
        MessageReference reference,
        CancellationToken ct = default);
    Task<IReadOnlyList<Purchase>> GetByBudgetAsync(
        Guid budgetId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default);

    /// <summary>Deletes a purchase by its internal ID. Returns false if not found.</summary>
    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken ct = default);
}
