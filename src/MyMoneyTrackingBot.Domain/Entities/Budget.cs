namespace MyMoneyTrackingBot.Domain.Entities;

public sealed class Budget
{
    public const string DefaultPersonalName = "Personal";
    public const string DefaultCurrency = "EUR";

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Guid OwnerId { get; private set; }
    public string Currency { get; private set; } = DefaultCurrency;
    public DateTimeOffset CreatedAt { get; private set; }
    public bool IsPersonal { get; private set; }

    private Budget() { }

    public static Budget Create(
        Guid ownerId,
        string name,
        string currency)
    {
        if (ownerId == Guid.Empty)
            throw new ArgumentException(
                message: "Owner ID must not be empty.",
                paramName: nameof(ownerId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                message: "Budget name must not be empty.",
                paramName: nameof(name));
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new ArgumentException(
                message: "Currency must be a 3-character ISO 4217 code.",
                paramName: nameof(currency));

        return new Budget
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = name.Trim(),
            Currency = currency.Trim().ToUpperInvariant(),
            CreatedAt = DateTimeOffset.UtcNow,
            IsPersonal = false
        };
    }

    public static Budget CreatePersonal(Guid ownerId)
    {
        var budget = Create(
            ownerId: ownerId,
            name: DefaultPersonalName,
            currency: DefaultCurrency);
        budget.IsPersonal = true;
        return budget;
    }

    internal static Budget Reconstitute(
        Guid id,
        string name,
        Guid ownerId,
        string currency,
        DateTimeOffset createdAt,
        bool isPersonal)
    {
        return new Budget
        {
            Id = id,
            Name = name,
            OwnerId = ownerId,
            Currency = currency,
            CreatedAt = createdAt,
            IsPersonal = isPersonal
        };
    }
}
