using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.MessageParsing;
using MyMoneyTrackingBot.Bot.Sessions;
using Telegram.Bot;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class UpdateHandlerFactory
{
    private readonly IApiClient apiClient;
    private readonly ITelegramBotClient botClient;
    private readonly RegexMessageParser parser;
    private readonly IBudgetCreationSessionStore sessionStore;
    private readonly ILoggerFactory loggerFactory;

    public UpdateHandlerFactory(
        IApiClient apiClient,
        ITelegramBotClient botClient,
        RegexMessageParser parser,
        IBudgetCreationSessionStore sessionStore,
        ILoggerFactory loggerFactory)
    {
        this.apiClient = apiClient;
        this.botClient = botClient;
        this.parser = parser;
        this.sessionStore = sessionStore;
        this.loggerFactory = loggerFactory;
    }

    public UpdateHandler Create()
    {
        var deleteHandler = new DeleteCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            logger: this.loggerFactory.CreateLogger<DeleteCommandHandler>());

        var setBudgetHandler = new SetBudgetCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            logger: this.loggerFactory.CreateLogger<SetBudgetCommandHandler>());

        var createBudgetHandler = new CreateBudgetCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            sessionStore: this.sessionStore,
            logger: this.loggerFactory.CreateLogger<CreateBudgetCommandHandler>());

        IReadOnlyList<CommandHandler> handlers =
        [
            new StartCommandHandler(botClient: this.botClient),
            new HelpCommandHandler(botClient: this.botClient),
            new SetCurrencyCommandHandler(botClient: this.botClient, apiClient: this.apiClient),
            deleteHandler,
            setBudgetHandler,
            createBudgetHandler,
            new CreateBudgetTextInputHandler(botClient: this.botClient, sessionStore: this.sessionStore),
            new PurchaseHandler(
                botClient: this.botClient,
                apiClient: this.apiClient,
                parser: this.parser,
                sessionStore: this.sessionStore,
                logger: this.loggerFactory.CreateLogger<PurchaseHandler>()),
        ];

        return new UpdateHandler(
            handlers: handlers,
            apiClient: this.apiClient,
            botClient: this.botClient,
            sessionStore: this.sessionStore,
            logger: this.loggerFactory.CreateLogger<UpdateHandler>());
    }
}
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.Charts;
using MyMoneyTrackingBot.Bot.MessageParsing;
using MyMoneyTrackingBot.Bot.Sessions;
using Telegram.Bot;

namespace MyMoneyTrackingBot.Bot.Handlers;

public sealed class UpdateHandlerFactory
{
    private readonly IApiClient apiClient;
    private readonly ITelegramBotClient botClient;
    private readonly RegexMessageParser parser;
    private readonly IBudgetCreationSessionStore sessionStore;
    private readonly ILoggerFactory loggerFactory;

    public UpdateHandlerFactory(
        IApiClient apiClient,
        ITelegramBotClient botClient,
        RegexMessageParser parser,
        IBudgetCreationSessionStore sessionStore,
        ILoggerFactory loggerFactory)
    {
        this.apiClient = apiClient;
        this.botClient = botClient;
        this.parser = parser;
        this.sessionStore = sessionStore;
        this.loggerFactory = loggerFactory;
    }

    public UpdateHandler Create()
    {
        var deleteHandler = new DeleteCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            logger: this.loggerFactory.CreateLogger<DeleteCommandHandler>());

        var setBudgetHandler = new SetBudgetCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            logger: this.loggerFactory.CreateLogger<SetBudgetCommandHandler>());

        var createBudgetHandler = new CreateBudgetCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            sessionStore: this.sessionStore,
            logger: this.loggerFactory.CreateLogger<CreateBudgetCommandHandler>());

        var statsHandler = new StatsCommandHandler(
            botClient: this.botClient,
            apiClient: this.apiClient,
            chartGenerator: new PieChartGenerator(),
            logger: this.loggerFactory.CreateLogger<StatsCommandHandler>());

        IReadOnlyList<CommandHandler> handlers =
        [
            new StartCommandHandler(botClient: this.botClient),
            new HelpCommandHandler(botClient: this.botClient),
            new SetCurrencyCommandHandler(botClient: this.botClient, apiClient: this.apiClient),
            deleteHandler,
            setBudgetHandler,
            createBudgetHandler,
            statsHandler,
            new CreateBudgetTextInputHandler(botClient: this.botClient, sessionStore: this.sessionStore),
            new PurchaseHandler(
                botClient: this.botClient,
                apiClient: this.apiClient,
                parser: this.parser,
                sessionStore: this.sessionStore,
                logger: this.loggerFactory.CreateLogger<PurchaseHandler>()),
        ];

        return new UpdateHandler(
            handlers: handlers,
            apiClient: this.apiClient,
            botClient: this.botClient,
            sessionStore: this.sessionStore,
            logger: this.loggerFactory.CreateLogger<UpdateHandler>());
    }
}
