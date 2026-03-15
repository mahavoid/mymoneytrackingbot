using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Events;

namespace MyMoneyTrackingBot.Domain.Tests.Events;

public class DomainEventTests
{
    private static readonly Guid PurchaseId = Guid.NewGuid();
    private static readonly Guid BudgetId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTimeOffset OccurredAt = DateTimeOffset.UtcNow;

    // PurchaseCreatedEvent

    [Fact]
    public void PurchaseCreatedEvent_SetsAllProperties()
    {
        var evt = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 99.50m,
            Label: "groceries",
            OccurredAt: OccurredAt);

        Assert.Equal(PurchaseId, evt.PurchaseId);
        Assert.Equal(BudgetId, evt.BudgetId);
        Assert.Equal(UserId, evt.UserId);
        Assert.Equal(99.50m, evt.Amount);
        Assert.Equal("groceries", evt.Label);
        Assert.Equal(OccurredAt, evt.OccurredAt);
    }

    [Fact]
    public void PurchaseCreatedEvent_WithSameValues_AreEqual()
    {
        var a = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 10m,
            Label: "coffee",
            OccurredAt: OccurredAt);

        var b = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 10m,
            Label: "coffee",
            OccurredAt: OccurredAt);

        Assert.Equal(a, b);
    }

    [Fact]
    public void PurchaseCreatedEvent_WithDifferentValues_AreNotEqual()
    {
        var a = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 10m,
            Label: "coffee",
            OccurredAt: OccurredAt);

        var b = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 20m,
            Label: "coffee",
            OccurredAt: OccurredAt);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void PurchaseCreatedEvent_IsDomainEvent()
    {
        var evt = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 10m,
            Label: "coffee",
            OccurredAt: OccurredAt);

        Assert.IsAssignableFrom<DomainEvent>(evt);
    }

    // PurchaseDeletedEvent

    [Fact]
    public void PurchaseDeletedEvent_SetsAllProperties()
    {
        var evt = new PurchaseDeletedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            OccurredAt: OccurredAt);

        Assert.Equal(PurchaseId, evt.PurchaseId);
        Assert.Equal(BudgetId, evt.BudgetId);
        Assert.Equal(UserId, evt.UserId);
        Assert.Equal(OccurredAt, evt.OccurredAt);
    }

    [Fact]
    public void PurchaseDeletedEvent_WithSameValues_AreEqual()
    {
        var a = new PurchaseDeletedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            OccurredAt: OccurredAt);

        var b = new PurchaseDeletedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            OccurredAt: OccurredAt);

        Assert.Equal(a, b);
    }

    [Fact]
    public void PurchaseDeletedEvent_IsDomainEvent()
    {
        var evt = new PurchaseDeletedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            OccurredAt: OccurredAt);

        Assert.IsAssignableFrom<DomainEvent>(evt);
    }

    // BudgetMemberAddedEvent

    [Fact]
    public void BudgetMemberAddedEvent_SetsAllProperties()
    {
        var evt = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Contributor,
            OccurredAt: OccurredAt);

        Assert.Equal(BudgetId, evt.BudgetId);
        Assert.Equal(UserId, evt.UserId);
        Assert.Equal(BudgetMemberRole.Contributor, evt.Role);
        Assert.Equal(OccurredAt, evt.OccurredAt);
    }

    [Fact]
    public void BudgetMemberAddedEvent_WithSameValues_AreEqual()
    {
        var a = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Owner,
            OccurredAt: OccurredAt);

        var b = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Owner,
            OccurredAt: OccurredAt);

        Assert.Equal(a, b);
    }

    [Fact]
    public void BudgetMemberAddedEvent_WithDifferentRole_AreNotEqual()
    {
        var a = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Owner,
            OccurredAt: OccurredAt);

        var b = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Contributor,
            OccurredAt: OccurredAt);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void BudgetMemberAddedEvent_IsDomainEvent()
    {
        var evt = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Contributor,
            OccurredAt: OccurredAt);

        Assert.IsAssignableFrom<DomainEvent>(evt);
    }
}
