using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using MyMoneyTrackingBot.Bot;
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.Handlers;
using MyMoneyTrackingBot.Bot.MessageParsing;
using MyMoneyTrackingBot.Bot.Options;
using MyMoneyTrackingBot.Bot.Sessions;
using Polly;
using Serilog;
using Telegram.Bot;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog(cfg => cfg
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext());

builder.Services.Configure<BotOptions>(builder.Configuration.GetSection("Bot"));
builder.Services.Configure<ApiClientOptions>(builder.Configuration.GetSection("ApiClient"));

builder.Services.AddSingleton<ITelegramBotClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<BotOptions>>().Value;
    var token = options.Token.Trim();
    if (string.IsNullOrWhiteSpace(token))
        throw new InvalidOperationException(
            "Telegram bot token is not configured. Set Bot__Token environment variable.");
    try
    {
        return new TelegramBotClient(token);
    }
    catch (ArgumentException ex)
    {
        throw new InvalidOperationException(
            $"Telegram bot token is invalid: '{token}'. " +
            "Expected format: <digits>:<35+ alphanumeric chars> (e.g. 123456789:AABBccDDeeFFggHHiiJJkkLLmmNNooP). " +
            $"Original error: {ex.Message}",
            innerException: ex);
    }
});

builder.Services.AddHttpClient<IApiClient, HttpApiClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<ApiClientOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.DefaultRequestHeaders.Add("X-Api-Key", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
}).AddResilienceHandler("retry", (pipelineBuilder, context) =>
{
    var options = context.ServiceProvider
        .GetRequiredService<IOptions<ApiClientOptions>>()
        .Value;

    pipelineBuilder.AddRetry(new HttpRetryStrategyOptions
    {
        MaxRetryAttempts = options.RetryCount,
        BackoffType = DelayBackoffType.Exponential,
        Delay = TimeSpan.FromSeconds(options.RetryBaseDelaySeconds),
        UseJitter = true,
        ShouldHandle = static args => args.Outcome switch
        {
            { Exception: HttpRequestException } => PredicateResult.True(),
            { Result: { } r } when (int)r.StatusCode >= 500 || (int)r.StatusCode == 429
                => PredicateResult.True(),
            _ => PredicateResult.False()
        }
    });
});

builder.Services.AddSingleton<RegexMessageParser>();
builder.Services.AddSingleton<IBudgetCreationSessionStore, BudgetCreationSessionStore>();
builder.Services.AddTransient<UpdateHandlerFactory>();
builder.Services.AddTransient<UpdateHandler>(sp => sp.GetRequiredService<UpdateHandlerFactory>().Create());
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
