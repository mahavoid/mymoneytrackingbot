namespace MyMoneyTrackingBot.Domain.Events;

using Entities;

public sealed record BudgetMemberAddedEvent(
    Guid BudgetId,
    Guid UserId,
    BudgetMemberRole Role,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);
