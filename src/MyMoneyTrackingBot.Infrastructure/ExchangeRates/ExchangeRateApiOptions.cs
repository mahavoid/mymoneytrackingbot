namespace MyMoneyTrackingBot.Infrastructure.ExchangeRates;

internal sealed class ExchangeRateApiOptions
{
    public const string SectionName = "ExchangeRateApi";

    public string ApiKey { get; init; } = string.Empty;
}