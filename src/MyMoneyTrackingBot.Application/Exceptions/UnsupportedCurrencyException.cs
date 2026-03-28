namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class UnsupportedCurrencyException : Exception
{
    public string Currency { get; }

    public UnsupportedCurrencyException(string currency)
        : base($"Currency '{currency}' is not supported or could not be resolved.")
    {
        this.Currency = currency;
    }
}
