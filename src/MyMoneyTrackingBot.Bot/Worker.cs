using MyMoneyTrackingBot.Bot.Handlers;
using Telegram.Bot;

namespace MyMoneyTrackingBot.Bot;

public sealed class Worker : BackgroundService
{
    private readonly ITelegramBotClient botClient;
    private readonly UpdateHandler updateHandler;
    private readonly ILogger<Worker> logger;

    public Worker(
        ITelegramBotClient botClient,
        UpdateHandler updateHandler,
        ILogger<Worker> logger)
    {
        this.botClient = botClient;
        this.updateHandler = updateHandler;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        this.logger.LogInformation("Bot polling started.");

        var offset = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var updates = await this.botClient.GetUpdates(
                    offset: offset,
                    timeout: 30,
                    cancellationToken: stoppingToken);

                foreach (var update in updates)
                {
                    try
                    {
                        await this.updateHandler.Handle(
                            update: update,
                            ct: stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        this.logger.LogError(
                            exception: ex,
                            message: "Unhandled exception while processing update {UpdateId}",
                            update.Id);
                    }

                    offset = update.Id + 1;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                this.logger.LogError(
                    exception: ex,
                    message: "Error polling for updates. Retrying in 5 seconds.");

                await Task.Delay(
                    delay: TimeSpan.FromSeconds(5),
                    cancellationToken: stoppingToken);
            }
        }

        this.logger.LogInformation("Bot polling stopped.");
    }
}
