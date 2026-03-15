namespace MyMoneyTrackingBot.Domain.Events;

public abstract record DomainEvent(DateTimeOffset OccurredAt);
