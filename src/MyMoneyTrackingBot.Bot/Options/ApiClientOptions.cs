namespace MyMoneyTrackingBot.Bot.Options;

public sealed class ApiClientOptions
{
    public string BaseUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
    public int RetryCount { get; init; } = 3;
    public double RetryBaseDelaySeconds { get; init; } = 1.0;
}
