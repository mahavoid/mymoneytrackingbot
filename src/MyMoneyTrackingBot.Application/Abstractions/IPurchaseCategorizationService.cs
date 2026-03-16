using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IPurchaseCategorizationService
{
    Task<Category> CategorizePurchaseAsync(
        string label,
        CancellationToken ct = default);
}
