namespace MyMoneyTrackingBot.Domain.Events;

public sealed record PurchaseDeletedEvent(
    Guid PurchaseId,
    Guid BudgetId,
    Guid UserId,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);
