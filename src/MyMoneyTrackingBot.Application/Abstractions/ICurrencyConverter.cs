namespace MyMoneyTrackingBot.Application.Abstractions;

public interface ICurrencyConverter
{
    Task<decimal> Convert(
        decimal amount,
        string fromCurrency,
        string toCurrency,
        CancellationToken ct = default);
}
