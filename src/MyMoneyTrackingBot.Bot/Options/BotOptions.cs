namespace MyMoneyTrackingBot.Bot.Options;

public sealed class BotOptions
{
    public string Token { get; init; } = string.Empty;
    public bool UseWebhook { get; init; }
    public string? WebhookUrl { get; init; }
    public string? WebhookSecretToken { get; init; }
}
