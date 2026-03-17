using FluentAssertions;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class BudgetMemberTests
{
    private static readonly Guid BudgetId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Create_SetsAllProperties()
    {
        // Act
        var member = BudgetMember.Create(
            budgetId: BudgetId,
            userId: UserId,
            role: BudgetMemberRole.Contributor);

        // Assert
        member.BudgetId.Should().Be(BudgetId);
        member.UserId.Should().Be(UserId);
        member.Role.Should().Be(BudgetMemberRole.Contributor);
        member.JoinedAt.Should().NotBe(default);
    }

    [Fact]
    public void Create_WithEmptyBudgetId_ThrowsArgumentException()
    {
        // Act
        var act = () => BudgetMember.Create(
            budgetId: Guid.Empty,
            userId: UserId,
            role: BudgetMemberRole.Contributor);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyUserId_ThrowsArgumentException()
    {
        // Act
        var act = () => BudgetMember.Create(
            budgetId: BudgetId,
            userId: Guid.Empty,
            role: BudgetMemberRole.Contributor);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CreateOwner_SetsOwnerRole()
    {
        // Act
        var member = BudgetMember.CreateOwner(
            budgetId: BudgetId,
            userId: UserId);

        // Assert
        member.Role.Should().Be(BudgetMemberRole.Owner);
        member.BudgetId.Should().Be(BudgetId);
        member.UserId.Should().Be(UserId);
    }

    [Fact]
    public void CreateContributor_SetsContributorRole()
    {
        // Act
        var member = BudgetMember.CreateContributor(
            budgetId: BudgetId,
            userId: UserId);

        // Assert
        member.Role.Should().Be(BudgetMemberRole.Contributor);
        member.BudgetId.Should().Be(BudgetId);
        member.UserId.Should().Be(UserId);
    }

    [Fact]
    public void CreateOwner_WithEmptyBudgetId_ThrowsArgumentException()
    {
        // Act
        var act = () => BudgetMember.CreateOwner(
            budgetId: Guid.Empty,
            userId: UserId);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CreateContributor_WithEmptyUserId_ThrowsArgumentException()
    {
        // Act
        var act = () => BudgetMember.CreateContributor(
            budgetId: BudgetId,
            userId: Guid.Empty);

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
