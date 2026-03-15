namespace MyMoneyTrackingBot.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(
        decimal amount,
        string currency)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(
                paramName: nameof(amount),
                message: "Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new ArgumentException(
                message: "Currency must be a 3-character ISO 4217 code.",
                paramName: nameof(currency));

        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
    }

    public override string ToString()
    {
        var formatted = Amount.ToString(
            format: "F2",
            provider: System.Globalization.CultureInfo.InvariantCulture);
        return $"{formatted} {Currency}";
    }
}
