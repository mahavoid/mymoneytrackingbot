namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache;

internal sealed record ExchangeRateCacheRow(
    string BaseCurrency,
    string TargetCurrency,
    decimal Rate,
    DateTimeOffset FetchedAt);
