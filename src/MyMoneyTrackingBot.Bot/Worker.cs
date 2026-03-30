using MyMoneyTrackingBot.Bot.Handlers;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace MyMoneyTrackingBot.Bot;

public sealed class Worker : BackgroundService
{
    private static readonly BotCommand[] PrivateCommands =
    [
        new BotCommand { Command = "start", Description = "Show welcome message" },
        new BotCommand { Command = "help", Description = "Show all available commands" },
        new BotCommand { Command = "createbudget", Description = "Create a new budget" },
        new BotCommand { Command = "setbudget", Description = "Switch active budget" },
        new BotCommand { Command = "setcurrency", Description = "Set your default currency (e.g. /setcurrency USD)" },
        new BotCommand { Command = "delete", Description = "Delete a purchase (reply to it with this command)" },
        new BotCommand { Command = "stats", Description = "Show spending stats as a pie chart (e.g. /stats or /stats 2026-01)" },
    ];

    private static readonly BotCommand[] GroupCommands =
    [
        new BotCommand { Command = "start", Description = "Show welcome message" },
        new BotCommand { Command = "help", Description = "Show all available commands" },
        new BotCommand { Command = "createbudget", Description = "Create a new budget for this chat" },
        new BotCommand { Command = "setbudget", Description = "Switch active budget for this chat" },
        new BotCommand { Command = "setcurrency", Description = "Set your default currency (e.g. /setcurrency USD)" },
        new BotCommand { Command = "delete", Description = "Delete a purchase (reply to it with this command)" },
        new BotCommand { Command = "stats", Description = "Show spending stats as a pie chart (e.g. /stats or /stats 2026-01)" },
    ];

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

        await this.RegisterCommands(stoppingToken);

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

    private async Task RegisterCommands(CancellationToken ct)
    {
        try
        {
            await this.botClient.SetMyCommands(
                commands: PrivateCommands,
                scope: new BotCommandScopeAllPrivateChats(),
                cancellationToken: ct);

            await this.botClient.SetMyCommands(
                commands: GroupCommands,
                scope: new BotCommandScopeAllGroupChats(),
                cancellationToken: ct);

            this.logger.LogInformation("Bot commands registered successfully.");
        }
        catch (Exception ex)
        {
            this.logger.LogError(
                exception: ex,
                message: "Failed to register bot commands.");
        }
    }
}
