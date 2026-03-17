using Microsoft.Extensions.Options;
using MyMoneyTrackingBot.Bot;
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.Handlers;
using MyMoneyTrackingBot.Bot.MessageParsing;
using MyMoneyTrackingBot.Bot.Options;
using Serilog;
using Telegram.Bot;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog(cfg => cfg
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"));

builder.Services.Configure<BotOptions>(builder.Configuration.GetSection("Bot"));
builder.Services.Configure<ApiClientOptions>(builder.Configuration.GetSection("ApiClient"));

builder.Services.AddSingleton<ITelegramBotClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<BotOptions>>().Value;
    return new TelegramBotClient(options.Token);
});

builder.Services.AddHttpClient<IApiClient, HttpApiClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<ApiClientOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.DefaultRequestHeaders.Add("X-Api-Key", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

builder.Services.AddSingleton<RegexMessageParser>();
builder.Services.AddTransient<UpdateHandler>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
