using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class BudgetMemberTests
{
    private static readonly Guid BudgetId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Create_SetsAllProperties()
    {
        var member = BudgetMember.Create(
            budgetId: BudgetId,
            userId: UserId,
            role: BudgetMemberRole.Contributor);

        Assert.Equal(BudgetId, member.BudgetId);
        Assert.Equal(UserId, member.UserId);
        Assert.Equal(BudgetMemberRole.Contributor, member.Role);
        Assert.NotEqual(default, member.JoinedAt);
    }

    [Fact]
    public void Create_WithEmptyBudgetId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => BudgetMember.Create(
            budgetId: Guid.Empty,
            userId: UserId,
            role: BudgetMemberRole.Contributor));
    }

    [Fact]
    public void Create_WithEmptyUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => BudgetMember.Create(
            budgetId: BudgetId,
            userId: Guid.Empty,
            role: BudgetMemberRole.Contributor));
    }

    [Fact]
    public void CreateOwner_SetsOwnerRole()
    {
        var member = BudgetMember.CreateOwner(
            budgetId: BudgetId,
            userId: UserId);

        Assert.Equal(BudgetMemberRole.Owner, member.Role);
        Assert.Equal(BudgetId, member.BudgetId);
        Assert.Equal(UserId, member.UserId);
    }

    [Fact]
    public void CreateContributor_SetsContributorRole()
    {
        var member = BudgetMember.CreateContributor(
            budgetId: BudgetId,
            userId: UserId);

        Assert.Equal(BudgetMemberRole.Contributor, member.Role);
        Assert.Equal(BudgetId, member.BudgetId);
        Assert.Equal(UserId, member.UserId);
    }

    [Fact]
    public void CreateOwner_WithEmptyBudgetId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => BudgetMember.CreateOwner(
            budgetId: Guid.Empty,
            userId: UserId));
    }

    [Fact]
    public void CreateContributor_WithEmptyUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => BudgetMember.CreateContributor(
            budgetId: BudgetId,
            userId: Guid.Empty));
    }
}
