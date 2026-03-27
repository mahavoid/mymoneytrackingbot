namespace MyMoneyTrackingBot.Domain.Repositories;

public sealed record ExchangeRateCacheEntry(
    string BaseCurrency,
    string TargetCurrency,
    decimal Rate,
    DateTimeOffset FetchedAt);

public interface IExchangeRateCacheRepository
{
    Task<ExchangeRateCacheEntry?> GetRate(
        string baseCurrency,
        string targetCurrency,
        CancellationToken ct = default);

    Task Insert(
        ExchangeRateCacheEntry entry,
        CancellationToken ct = default);
}
