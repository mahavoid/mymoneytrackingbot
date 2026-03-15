using Optional;

namespace MyMoneyTrackingBot.Domain.Entities;

public sealed class Category
{
    public Guid Id { get; private set; }
    public Option<Guid> BudgetId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public IReadOnlyList<string> Keywords { get; private set; } = Array.Empty<string>();
    public bool IsSystem { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Category() { }

    public static Category CreateSystem(
        string name,
        IEnumerable<string> keywords)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                message: "Category name must not be empty.",
                paramName: nameof(name));

        return new Category
        {
            Id = Guid.NewGuid(),
            BudgetId = Option.None<Guid>(),
            Name = name.Trim(),
            Keywords = keywords.Select(k => k.ToLowerInvariant()).ToArray(),
            IsSystem = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public static Category CreateCustom(
        Guid budgetId,
        string name,
        IEnumerable<string> keywords)
    {
        if (budgetId == Guid.Empty)
            throw new ArgumentException(
                message: "Budget ID must not be empty.",
                paramName: nameof(budgetId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                message: "Category name must not be empty.",
                paramName: nameof(name));

        return new Category
        {
            Id = Guid.NewGuid(),
            BudgetId = budgetId.Some(),
            Name = name.Trim(),
            Keywords = keywords.Select(k => k.ToLowerInvariant()).ToArray(),
            IsSystem = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
