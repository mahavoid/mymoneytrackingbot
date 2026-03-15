namespace MyMoneyTrackingBot.Domain.Events;

public sealed record PurchaseCreatedEvent(
    Guid PurchaseId,
    Guid BudgetId,
    Guid UserId,
    decimal Amount,
    string Label,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);
