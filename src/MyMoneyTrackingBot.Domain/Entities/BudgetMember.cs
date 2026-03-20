namespace MyMoneyTrackingBot.Domain.Entities;

public enum BudgetMemberRole
{
    Owner,
    Contributor
}

public sealed class BudgetMember
{
    public Guid BudgetId { get; private set; }
    public Guid UserId { get; private set; }
    public BudgetMemberRole Role { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    private BudgetMember() { }

    public static BudgetMember Create(
        Guid budgetId,
        Guid userId,
        BudgetMemberRole role)
    {
        if (budgetId == Guid.Empty)
            throw new ArgumentException(
                message: "Budget ID must not be empty.",
                paramName: nameof(budgetId));
        if (userId == Guid.Empty)
            throw new ArgumentException(
                message: "User ID must not be empty.",
                paramName: nameof(userId));

        return new BudgetMember
        {
            BudgetId = budgetId,
            UserId = userId,
            Role = role,
            JoinedAt = DateTimeOffset.UtcNow
        };
    }

    public static BudgetMember CreateOwner(
        Guid budgetId,
        Guid userId) =>
        Create(
            budgetId: budgetId,
            userId: userId,
            role: BudgetMemberRole.Owner);

    public static BudgetMember CreateContributor(
        Guid budgetId,
        Guid userId) =>
        Create(
            budgetId: budgetId,
            userId: userId,
            role: BudgetMemberRole.Contributor);

    internal static BudgetMember Reconstitute(
        Guid budgetId,
        Guid userId,
        string role,
        DateTimeOffset joinedAt)
    {
        return new BudgetMember
        {
            BudgetId = budgetId,
            UserId = userId,
            Role = role switch
            {
                "owner" => BudgetMemberRole.Owner,
                "contributor" => BudgetMemberRole.Contributor,
                _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(role),
                    message: $"Unknown budget member role: '{role}'.")
            },
            JoinedAt = joinedAt
        };
    }
}
