using FluentAssertions;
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
        // Act
        var evt = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 99.50m,
            Label: "groceries",
            OccurredAt: OccurredAt);

        // Assert
        evt.PurchaseId.Should().Be(PurchaseId);
        evt.BudgetId.Should().Be(BudgetId);
        evt.UserId.Should().Be(UserId);
        evt.Amount.Should().Be(99.50m);
        evt.Label.Should().Be("groceries");
        evt.OccurredAt.Should().Be(OccurredAt);
    }

    [Fact]
    public void PurchaseCreatedEvent_WithSameValues_AreEqual()
    {
        // Arrange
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

        // Assert
        a.Should().Be(b);
    }

    [Fact]
    public void PurchaseCreatedEvent_WithDifferentValues_AreNotEqual()
    {
        // Arrange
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

        // Assert
        a.Should().NotBe(b);
    }

    [Fact]
    public void PurchaseCreatedEvent_IsDomainEvent()
    {
        // Act
        var evt = new PurchaseCreatedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            Amount: 10m,
            Label: "coffee",
            OccurredAt: OccurredAt);

        // Assert
        evt.Should().BeAssignableTo<DomainEvent>();
    }

    // PurchaseDeletedEvent

    [Fact]
    public void PurchaseDeletedEvent_SetsAllProperties()
    {
        // Act
        var evt = new PurchaseDeletedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            OccurredAt: OccurredAt);

        // Assert
        evt.PurchaseId.Should().Be(PurchaseId);
        evt.BudgetId.Should().Be(BudgetId);
        evt.UserId.Should().Be(UserId);
        evt.OccurredAt.Should().Be(OccurredAt);
    }

    [Fact]
    public void PurchaseDeletedEvent_WithSameValues_AreEqual()
    {
        // Arrange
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

        // Assert
        a.Should().Be(b);
    }

    [Fact]
    public void PurchaseDeletedEvent_IsDomainEvent()
    {
        // Act
        var evt = new PurchaseDeletedEvent(
            PurchaseId: PurchaseId,
            BudgetId: BudgetId,
            UserId: UserId,
            OccurredAt: OccurredAt);

        // Assert
        evt.Should().BeAssignableTo<DomainEvent>();
    }

    // BudgetMemberAddedEvent

    [Fact]
    public void BudgetMemberAddedEvent_SetsAllProperties()
    {
        // Act
        var evt = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Contributor,
            OccurredAt: OccurredAt);

        // Assert
        evt.BudgetId.Should().Be(BudgetId);
        evt.UserId.Should().Be(UserId);
        evt.Role.Should().Be(BudgetMemberRole.Contributor);
        evt.OccurredAt.Should().Be(OccurredAt);
    }

    [Fact]
    public void BudgetMemberAddedEvent_WithSameValues_AreEqual()
    {
        // Arrange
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

        // Assert
        a.Should().Be(b);
    }

    [Fact]
    public void BudgetMemberAddedEvent_WithDifferentRole_AreNotEqual()
    {
        // Arrange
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

        // Assert
        a.Should().NotBe(b);
    }

    [Fact]
    public void BudgetMemberAddedEvent_IsDomainEvent()
    {
        // Act
        var evt = new BudgetMemberAddedEvent(
            BudgetId: BudgetId,
            UserId: UserId,
            Role: BudgetMemberRole.Contributor,
            OccurredAt: OccurredAt);

        // Assert
        evt.Should().BeAssignableTo<DomainEvent>();
    }
}
