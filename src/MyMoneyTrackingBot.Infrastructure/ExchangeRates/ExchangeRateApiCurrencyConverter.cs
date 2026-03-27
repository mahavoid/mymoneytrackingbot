using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Infrastructure.ExchangeRates;

internal sealed class ExchangeRateApiCurrencyConverter : ICurrencyConverter
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(12);
    private const string EurBase = "EUR";

    private readonly IExchangeRateCacheRepository cacheRepository;
    private readonly IHttpClientFactory httpClientFactory;
    private readonly string exchangeRateApiKey;
    private readonly ILogger<ExchangeRateApiCurrencyConverter> logger;

    public ExchangeRateApiCurrencyConverter(
        IExchangeRateCacheRepository cacheRepository,
        IHttpClientFactory httpClientFactory,
        IOptions<ExchangeRateApiOptions> options,
        ILogger<ExchangeRateApiCurrencyConverter> logger)
    {
        this.cacheRepository = cacheRepository;
        this.httpClientFactory = httpClientFactory;
        this.exchangeRateApiKey = options.Value.ApiKey;
        this.logger = logger;
    }

    public async Task<decimal> Convert(
        decimal amount,
        string fromCurrency,
        string toCurrency,
        CancellationToken ct = default)
    {
        if (fromCurrency == toCurrency)
            return amount;

        var rateFrom = await this.GetOrFetchEurRate(currency: fromCurrency, ct: ct);
        var rateTo = await this.GetOrFetchEurRate(currency: toCurrency, ct: ct);

        return amount * (rateTo / rateFrom);
    }

    private async Task<decimal> GetOrFetchEurRate(string currency, CancellationToken ct)
    {
        if (currency == EurBase)
            return 1.0m;

        var cached = await this.cacheRepository.GetRate(
            baseCurrency: EurBase,
            targetCurrency: currency,
            ct: ct);

        if (cached is not null && DateTimeOffset.UtcNow - cached.FetchedAt < CacheDuration)
            return cached.Rate;

        try
        {
            var client = this.httpClientFactory.CreateClient(name: "OpenExchangeRates");
            var url = $"https://v6.exchangerate-api.com/v6/{this.exchangeRateApiKey}/latest/{EurBase}";

            var response = await client.GetFromJsonAsync<OpenExchangeRatesResponse>(
                requestUri: url,
                cancellationToken: ct);

            if (response?.ConversionRates is null || !response.ConversionRates.TryGetValue(currency, out var rate))
                throw new UnsupportedCurrencyException(currency);

            var entry = new ExchangeRateCacheEntry(
                BaseCurrency: EurBase,
                TargetCurrency: currency,
                Rate: rate,
                FetchedAt: DateTimeOffset.UtcNow);

            await this.cacheRepository.Insert(entry: entry, ct: ct);

            return rate;
        }
        catch (UnsupportedCurrencyException)
        {
            throw;
        }
        catch (Exception ex) when (cached is not null)
        {
            this.logger.LogWarning(
                exception: ex,
                message: "OpenExchangeRates API call failed for currency {Currency}. Using stale cached rate.",
                args: currency);

            return cached.Rate;
        }
        catch (Exception)
        {
            throw new UnsupportedCurrencyException(currency);
        }
    }

    private sealed class OpenExchangeRatesResponse
    {
        [JsonPropertyName("conversion_rates")]
        public Dictionary<string, decimal>? ConversionRates { get; init; }
    }
}
