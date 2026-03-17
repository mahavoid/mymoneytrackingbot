using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IPurchaseCategorizationService
{
    Task<Category> CategorizePurchase(
        string label,
        CancellationToken ct = default);
}
