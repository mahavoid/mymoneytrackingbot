using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.Handlers;
using MyMoneyTrackingBot.Bot.MessageParsing;
using MyMoneyTrackingBot.Bot.Sessions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace MyMoneyTrackingBot.Bot.Tests.Handlers;

public sealed class UpdateHandlerTests
{
    private readonly IApiClient apiClient = Substitute.For<IApiClient>();
    private readonly ITelegramBotClient botClient = Substitute.For<ITelegramBotClient>();
    private readonly RegexMessageParser parser = new();
    private readonly IBudgetCreationSessionStore sessionStore = new BudgetCreationSessionStore();
    private readonly UpdateHandler sut;

    private static readonly UserResponse DefaultUserResponse = new(
        Id: Guid.NewGuid(),
        TelegramUserId: 100L,
        TelegramUsername: "testuser",
        PersonalChatId: 999L,
        CreatedAt: DateTimeOffset.UtcNow);

    private static readonly BudgetResponse DefaultBudgetResponse = new(
        Id: Guid.NewGuid(),
        Name: "My Budget",
        OwnerId: Guid.NewGuid(),
        Currency: "EUR",
        CreatedAt: DateTimeOffset.UtcNow);

    private static readonly PurchaseResponse DefaultPurchaseResponse = new(
        Id: Guid.NewGuid(),
        BudgetId: Guid.NewGuid(),
        UserId: Guid.NewGuid(),
        ChatId: Guid.NewGuid(),
        CategoryId: Guid.NewGuid(),
        CategoryName: "Food",
        Amount: 500m,
        Currency: "EUR",
        Label: "groceries",
        Comment: null,
        OriginalAmount: null,
        OriginalCurrency: null,
        TelegramMessageId: 42L,
        CreatedAt: DateTimeOffset.UtcNow);

    public UpdateHandlerTests()
    {
        this.sut = new UpdateHandlerFactory(
            apiClient: this.apiClient,
            botClient: this.botClient,
            parser: this.parser,
            sessionStore: this.sessionStore,
            loggerFactory: NullLoggerFactory.Instance)
            .Create();

        this.apiClient
            .EnsureUser(
                request: Arg.Any<EnsureUserRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultUserResponse);

        this.apiClient
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultPurchaseResponse);

        this.botClient
            .SendRequest(
                request: Arg.Any<SendMessageRequest>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new Message());

        this.botClient
            .SendRequest(
                request: Arg.Any<EditMessageTextRequest>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new Message());

        this.botClient
            .SendRequest(
                request: Arg.Any<AnswerCallbackQueryRequest>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(true);

        this.botClient
            .SendRequest(
                request: Arg.Any<SendPhotoRequest>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new Message());

        this.botClient
            .SendRequest(
                request: Arg.Any<DeleteMessageRequest>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(true);
    }

    // -------------------------------------------------------------------------
    // Update with no message — ignored
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_UpdateWithNoMessage_DoesNothing()
    {
        var update = new Update { Id = 1 };

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .DidNotReceive()
            .EnsureUser(
                request: Arg.Any<EnsureUserRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // EnsureUser is called on every update
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_PrivateChatUpdate_EnsuresUserWithPersonalChatId()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/start");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .EnsureUser(
                request: Arg.Is<EnsureUserRequest>(
                    r => r.TelegramUserId == 100L
                      && r.PersonalChatId == 999L),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_GroupChatUpdate_EnsuresUserWithoutPersonalChatId()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: -1001234567890L,
            chatType: ChatType.Group,
            text: "/start");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .EnsureUser(
                request: Arg.Is<EnsureUserRequest>(
                    r => r.TelegramUserId == 100L
                      && r.PersonalChatId == null),
                ct: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // /start command
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_StartCommandInPrivateChat_SendsPrivateGreeting()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/start");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("Hello!")
                      && r.Text.Contains("personal budget")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_StartCommandInGroupChat_SendsGroupGreeting()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: -1001234567890L,
            chatType: ChatType.Group,
            text: "/start");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("Hi!")
                      && r.Text.Contains("shared expenses")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_StartCommandInPrivateChat_DoesNotCallRecordPurchase()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/start");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .DidNotReceive()
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // Plain text → purchase recording
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_PlainTextMessage_CallsRecordPurchaseWithCorrectParameters()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "500 groceries",
            messageId: 42);

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .RecordPurchase(
                request: Arg.Is<RecordPurchaseRequest>(
                    r => r.TelegramUserId == 100L
                      && r.TelegramChatId == 999L
                      && r.Amount == 500m
                      && r.Label == "groceries"
                      && r.Comment == null
                      && r.TelegramMessageId == 42L
                      && !r.IsGroup),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PlainTextMessageWithComment_PassesCommentToApi()
    {
        this.apiClient
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultPurchaseResponse with { Comment = "weekly shop at lidl" });

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "500 groceries # weekly shop at lidl");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .RecordPurchase(
                request: Arg.Is<RecordPurchaseRequest>(
                    r => r.Comment == "weekly shop at lidl"),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PlainTextMessageWithLowercaseCurrency_PassesUppercaseCurrencyToApi()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "100 rub taxi");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .RecordPurchase(
                request: Arg.Is<RecordPurchaseRequest>(
                    r => r.Amount == 100m
                      && r.Currency == "RUB"
                      && r.Label == "taxi"),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PlainTextMessage_RepliesWithConfirmation()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "500 groceries");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("✅")
                      && r.Text.Contains("groceries")
                      && r.Text.Contains("Food")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MultiLinePurchaseMessage_CallsRecordPurchaseForEachLine()
    {
        var message = """
            500 groceries
            12.50 coffee
            """;

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: message);

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(2)
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CommentOnlyMessage_DoesNotCallRecordPurchase()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "# just a note");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .DidNotReceive()
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_GroupChatPurchase_PassesIsGroupTrueAndChatTitle()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: -1001234567890L,
            chatType: ChatType.Group,
            text: "500 groceries",
            chatTitle: "Family expenses");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .RecordPurchase(
                request: Arg.Is<RecordPurchaseRequest>(
                    r => r.IsGroup
                      && r.ChatTitle == "Family expenses"),
                ct: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // /delete command
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_DeleteCommandWithoutReply_SendsWarningMessage()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/delete");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("Please reply")),
                cancellationToken: Arg.Any<CancellationToken>());

        await this.apiClient
            .DidNotReceive()
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandWithReply_SendsConfirmationPromptWithoutCallingApi()
    {
        var update = BuildUpdateWithReply(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/delete",
            referencedMessageId: 42);

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("Are you sure")),
                cancellationToken: Arg.Any<CancellationToken>());

        await this.apiClient
            .DidNotReceive()
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandWithReply_ConfirmationPromptContainsCorrectCallbackData()
    {
        var update = BuildUpdateWithReply(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/delete",
            referencedMessageId: 42);

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        var sentRequest = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as SendMessageRequest)
            .FirstOrDefault(r => r?.Text.Contains("Are you sure") == true);

        sentRequest.Should().NotBeNull();

        var keyboard = sentRequest!.ReplyMarkup as InlineKeyboardMarkup;
        keyboard.Should().NotBeNull();

        var allButtons = keyboard!.InlineKeyboard.SelectMany(row => row).ToList();
        allButtons.Should().Contain(btn => btn.CallbackData == "deleteconfirm:42:100:0");
        allButtons.Should().Contain(btn => btn.CallbackData == "deletecancel");
    }

    // -------------------------------------------------------------------------
    // Delete confirm callback
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_DeleteConfirmCallback_CallsDeletePurchaseByMessageWithCorrectParameters()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(new DeletePurchasesResponse(DeletedPurchases: [DefaultPurchaseResponse]));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deleteconfirm:42:100:0");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .DeletePurchaseByMessage(
                request: Arg.Is<DeletePurchaseByMessageRequest>(
                    r => r.TelegramChatId == 999L
                      && r.ReferencedMessageId == 42L
                      && r.RequestingTelegramUserId == 100L
                      && !r.IsAdmin),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteConfirmCallback_WithSinglePurchase_EditsMessageWithSingularText()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(new DeletePurchasesResponse(DeletedPurchases: [DefaultPurchaseResponse]));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deleteconfirm:42:100:0");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.StartsWith("🗑 Purchase deleted:")
                         && r.Text.Contains("groceries")
                         && r.Text.Contains("500")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandWithMultiplePurchases_RepliesWithPluralMessage()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(new DeletePurchasesResponse(DeletedPurchases: Enumerable.Range(0, 3)
                .Select(_ => new PurchaseResponse(
                    Id: Guid.NewGuid(),
                    BudgetId: Guid.NewGuid(),
                    UserId: Guid.NewGuid(),
                    ChatId: Guid.NewGuid(),
                    CategoryId: Guid.NewGuid(),
                    CategoryName: "test",
                    Amount: 1m,
                    Currency: "USD",
                    Label: "test",
                    Comment: null,
                    OriginalAmount: null,
                    OriginalCurrency: null,
                    TelegramMessageId: 0,
                    CreatedAt: DateTimeOffset.UtcNow))
                .ToList()));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deleteconfirm:42:100:0");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.StartsWith("🗑 3 purchases deleted:")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandReturnsForbidden_RepliesWithPermissionError()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                statusCode: 403,
                message: "Forbidden"));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deleteconfirm:42:100:0");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("only delete your own")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteConfirmCallback_ReturnsNotFound_EditsMessageWithNotFoundError()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                statusCode: 404,
                message: "Not Found"));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deleteconfirm:42:100:0");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("No purchases found")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteConfirmCallback_ReturnsServerError_EditsMessageWithGenericError()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                statusCode: 500,
                message: "Internal Server Error"));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deleteconfirm:42:100:0");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("Something went wrong")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // Delete cancel callback
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_DeleteCancelCallback_EditsMessageWithCancelledText()
    {
        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "deletecancel");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("cancelled")),
                cancellationToken: Arg.Any<CancellationToken>());

        await this.apiClient
            .DidNotReceive()
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // Group chat with no budget — silent ignore
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_GroupChatPurchaseWithNoBudget_SilentlyIgnoresWithoutReply()
    {
        // Arrange
        this.apiClient
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                statusCode: 422,
                message: "Group chat has no budget."));

        var update = BuildUpdate(
            userId: 100L,
            chatId: -1001234567890L,
            chatType: ChatType.Group,
            text: "500 groceries");

        // Act
        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        // Assert
        await this.botClient
            .DidNotReceive()
            .SendRequest(
                request: Arg.Any<SendMessageRequest>(),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // Other slash commands are ignored
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_UnknownSlashCommand_DoesNotRecordPurchaseOrSendMessage()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/unknown_command");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .DidNotReceive()
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>());

        await this.botClient
            .DidNotReceive()
            .SendRequest(
                request: Arg.Any<SendMessageRequest>(),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // /createbudget command
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_CreateBudgetCommand_SendsNamePrompt()
    {
        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/createbudget");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("What should I call this budget")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidNameDuringSession_SendsCurrencyPrompt()
    {
        // Arrange — start a session first
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingName,
                Name: null,
                Currency: null,
                IsPersonal: null));

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "My Budget");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("currency")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidNameDuringSession_SendsValidationError()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingName,
                Name: null,
                Currency: null,
                IsPersonal: null));

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: new string('x', 101));

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("1 and 100 characters")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidCurrencyDuringSession_SendsTypeSelectionKeyboard()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingCurrency,
                Name: "My Budget",
                Currency: null,
                IsPersonal: null));

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "USD");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        var sentRequest = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as SendMessageRequest)
            .FirstOrDefault(r => r?.ReplyMarkup is InlineKeyboardMarkup);

        sentRequest.Should().NotBeNull();
        var keyboard = sentRequest!.ReplyMarkup as InlineKeyboardMarkup;
        keyboard.Should().NotBeNull();
        var allButtons = keyboard!.InlineKeyboard.SelectMany(row => row).ToList();
        allButtons.Should().Contain(btn => btn.CallbackData == "createbudgetpersonal");
        allButtons.Should().Contain(btn => btn.CallbackData == "createbudgetgroup");
    }

    [Fact]
    public async Task Handle_InvalidCurrencyDuringSession_SendsValidationError()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingCurrency,
                Name: "My Budget",
                Currency: null,
                IsPersonal: null));

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "EU");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(
                    r => r.Text.Contains("3-letter ISO")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PersonalTypeCallback_UpdatesSessionAndEditsMessageWithConfirmKeyboard()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingType,
                Name: "My Budget",
                Currency: "EUR",
                IsPersonal: null));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetpersonal");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        var editRequest = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as EditMessageTextRequest)
            .FirstOrDefault(r => r?.Text.Contains("personal") == true);

        editRequest.Should().NotBeNull();
        var keyboard = editRequest!.ReplyMarkup as InlineKeyboardMarkup;
        keyboard.Should().NotBeNull();
        var allButtons = keyboard!.InlineKeyboard.SelectMany(row => row).ToList();
        allButtons.Should().Contain(btn => btn.CallbackData == "createbudgetconfirm");
        allButtons.Should().Contain(btn => btn.CallbackData == "createbudgetcancel");

        this.sessionStore.TryGet(100L, 999L, out var updatedSession).Should().BeTrue();
        updatedSession!.IsPersonal.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_GroupTypeCallback_UpdatesSessionAndEditsMessageWithConfirmKeyboard()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingType,
                Name: "Family Budget",
                Currency: "USD",
                IsPersonal: null));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetgroup");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        var editRequest = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as EditMessageTextRequest)
            .FirstOrDefault(r => r?.Text.Contains("group") == true);

        editRequest.Should().NotBeNull();
        this.sessionStore.TryGet(100L, 999L, out var updatedSession).Should().BeTrue();
        updatedSession!.IsPersonal.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_TypeCallback_NoSession_EditsMessageWithExpiredText()
    {
        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetpersonal");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("Session expired")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreateBudgetConfirmCallback_CallsCreateBudget()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingType,
                Name: "My Budget",
                Currency: "EUR",
                IsPersonal: true));
        this.apiClient
            .CreateBudget(
                request: Arg.Any<CreateBudgetRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultBudgetResponse);

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetconfirm");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .CreateBudget(
                request: Arg.Is<CreateBudgetRequest>(
                    r => r.TelegramUserId == 100L
                      && r.Name == "My Budget"
                      && r.Currency == "EUR"
                      && r.IsPersonal),
                ct: Arg.Any<CancellationToken>());
        await this.apiClient
            .DidNotReceive()
            .SetActiveBudget(
                telegramChatId: Arg.Any<long>(),
                request: Arg.Any<SetActiveBudgetRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreateBudgetConfirmCallback_WithIsPersonalFalse_CreatesNonPersonalBudget()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingType,
                Name: "Team Budget",
                Currency: "USD",
                IsPersonal: false));
        this.apiClient
            .CreateBudget(
                request: Arg.Any<CreateBudgetRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultBudgetResponse);

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetconfirm");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .CreateBudget(
                request: Arg.Is<CreateBudgetRequest>(r => !r.IsPersonal),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreateBudgetConfirmCallback_NoSession_EditsMessageWithExpiredText()
    {
        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetconfirm");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("Session expired")),
                cancellationToken: Arg.Any<CancellationToken>());
        await this.apiClient
            .DidNotReceive()
            .CreateBudget(
                request: Arg.Any<CreateBudgetRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreateBudgetConfirmCallback_Success_EditsMessageWithSuccessText()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingType,
                Name: "My Budget",
                Currency: "EUR",
                IsPersonal: true));
        this.apiClient
            .CreateBudget(
                request: Arg.Any<CreateBudgetRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultBudgetResponse);

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetconfirm");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("✅")
                      && r.Text.Contains(DefaultBudgetResponse.Name)
                      && r.Text.Contains("/setbudget")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreateBudgetCancelCallback_RemovesSessionAndEditsMessage()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingName,
                Name: null,
                Currency: null,
                IsPersonal: null));

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: "createbudgetcancel");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<EditMessageTextRequest>(
                    r => r.Text.Contains("cancelled")),
                cancellationToken: Arg.Any<CancellationToken>());

        this.sessionStore.TryGet(100L, 999L, out _).Should().BeFalse();
    }

    [Fact]
    public async Task Handle_SlashCommandDuringSession_RemovesSession()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingName,
                Name: null,
                Currency: null,
                IsPersonal: null));

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/unknown_command");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        this.sessionStore.TryGet(100L, 999L, out _).Should().BeFalse();
    }

    [Fact]
    public async Task Handle_FreeTextDuringSession_DoesNotCallRecordPurchase()
    {
        // Arrange
        this.sessionStore.Set(
            userId: 100L,
            chatId: 999L,
            session: new CreateBudgetSession(
                Step: CreateBudgetStep.AwaitingName,
                Name: null,
                Currency: null,
                IsPersonal: null));

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "500 groceries");

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .DidNotReceive()
            .RecordPurchase(
                request: Arg.Any<RecordPurchaseRequest>(),
                ct: Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------------------------
    // /chart command
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Handle_ChartCommand_NoBudgets_SendsNoBudgetsMessage()
    {
        // Arrange
        this.apiClient
            .GetUserBudgets(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns([]);

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/chart");

        // Act
        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        // Assert
        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(r => r.Text.Contains("no budgets")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ChartCommand_WithBudgets_SendsBudgetSelectionKeyboard()
    {
        // Arrange
        this.apiClient
            .GetUserBudgets(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns([DefaultBudgetResponse]);

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/chart");

        // Act
        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        // Assert
        var sentMessage = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as SendMessageRequest)
            .FirstOrDefault(r => r?.ReplyMarkup is InlineKeyboardMarkup);

        sentMessage.Should().NotBeNull();
        var keyboard = (InlineKeyboardMarkup)sentMessage!.ReplyMarkup!;
        var allButtons = keyboard.InlineKeyboard.SelectMany(row => row).ToList();
        allButtons.Should().Contain(btn =>
            btn.CallbackData != null &&
            btn.CallbackData.StartsWith($"chart:{DefaultBudgetResponse.Id}:"));
    }

    [Fact]
    public async Task Handle_ChartCommand_WithExplicitMonth_CallbackDataContainsThatMonth()
    {
        // Arrange
        this.apiClient
            .GetUserBudgets(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns([DefaultBudgetResponse]);

        var update = BuildUpdate(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/chart 2026-01");

        // Act
        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        // Assert
        var sentMessage = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as SendMessageRequest)
            .FirstOrDefault(r => r?.ReplyMarkup is InlineKeyboardMarkup);

        sentMessage.Should().NotBeNull();
        var keyboard = (InlineKeyboardMarkup)sentMessage!.ReplyMarkup!;
        var button = keyboard.InlineKeyboard.SelectMany(row => row).First();
        button.CallbackData.Should().Contain("2026-01-01");
        button.CallbackData.Should().Contain("2026-01-31");
    }

    [Fact]
    public async Task Handle_ChartCallback_NoPurchases_SendsNoPurchasesMessage()
    {
        // Arrange
        var budgetId = DefaultBudgetResponse.Id;
        var summary = new BudgetSummaryResponse(
            BudgetId: budgetId,
            Currency: "EUR",
            TotalAmount: 0m,
            From: new DateOnly(2026, 3, 1),
            To: new DateOnly(2026, 3, 31),
            Categories: []);

        this.apiClient
            .GetBudgetSummary(
                budgetId: Arg.Any<Guid>(),
                requestingTelegramUserId: Arg.Any<long>(),
                from: Arg.Any<DateOnly?>(),
                to: Arg.Any<DateOnly?>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(summary);

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: $"chart:{budgetId}:2026-03-01:2026-03-31");

        // Act
        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        // Assert
        await this.botClient
            .Received(1)
            .SendRequest(
                request: Arg.Is<SendMessageRequest>(r => r.Text.Contains("No purchases")),
                cancellationToken: Arg.Any<CancellationToken>());

        await this.botClient
            .DidNotReceive()
            .SendRequest(
                request: Arg.Any<SendPhotoRequest>(),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ChartCallback_WithPurchases_SendsPieChartPhoto()
    {
        // Arrange
        var budgetId = DefaultBudgetResponse.Id;
        var summary = new BudgetSummaryResponse(
            BudgetId: budgetId,
            Currency: "EUR",
            TotalAmount: 650m,
            From: new DateOnly(2026, 3, 1),
            To: new DateOnly(2026, 3, 31),
            Categories:
            [
                new CategorySummaryResponse(
                    CategoryId: Guid.NewGuid(),
                    CategoryName: "Food",
                    TotalAmount: 400m,
                    PurchaseCount: 5),
                new CategorySummaryResponse(
                    CategoryId: Guid.NewGuid(),
                    CategoryName: "Transport",
                    TotalAmount: 250m,
                    PurchaseCount: 3),
            ]);

        this.apiClient
            .GetBudgetSummary(
                budgetId: Arg.Any<Guid>(),
                requestingTelegramUserId: Arg.Any<long>(),
                from: Arg.Any<DateOnly?>(),
                to: Arg.Any<DateOnly?>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(summary);

        var update = BuildCallbackUpdate(
            userId: 100L,
            chatId: 999L,
            callbackData: $"chart:{budgetId}:2026-03-01:2026-03-31");

        // Act
        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        // Assert — photo was sent (chart generated successfully)
        var photoRequest = this.botClient
            .ReceivedCalls()
            .Select(c => c.GetArguments()[0] as SendPhotoRequest)
            .FirstOrDefault(r => r is not null);

        photoRequest.Should().NotBeNull("a pie chart photo should have been sent");
        photoRequest!.Caption.Should().Contain("EUR");
        photoRequest.Caption.Should().Contain("650");
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static Update BuildUpdate(
        long userId,
        long chatId,
        ChatType chatType,
        string text,
        int messageId = 1,
        string? chatTitle = null,
        string? username = "testuser")
    {
        return new Update
        {
            Id = 1,
            Message = new Message
            {
                Id = messageId,
                From = new User { Id = userId, Username = username, FirstName = "Test", IsBot = false },
                Chat = new Chat { Id = chatId, Type = chatType, Title = chatTitle },
                Text = text,
                Date = DateTime.UtcNow
            }
        };
    }

    private static Update BuildUpdateWithReply(
        long userId,
        long chatId,
        ChatType chatType,
        string text,
        int referencedMessageId,
        int messageId = 2)
    {
        return new Update
        {
            Id = 1,
            Message = new Message
            {
                Id = messageId,
                From = new User { Id = userId, Username = "testuser", FirstName = "Test", IsBot = false },
                Chat = new Chat { Id = chatId, Type = chatType },
                Text = text,
                Date = DateTime.UtcNow,
                ReplyToMessage = new Message
                {
                    Id = referencedMessageId,
                    Date = DateTime.UtcNow,
                    Chat = new Chat { Id = chatId, Type = chatType }
                }
            }
        };
    }

    private static Update BuildCallbackUpdate(
        long userId,
        long chatId,
        string callbackData,
        int callbackMessageId = 10)
    {
        return new Update
        {
            Id = 1,
            CallbackQuery = new CallbackQuery
            {
                Id = "cbq1",
                From = new User { Id = userId, Username = "testuser", FirstName = "Test", IsBot = false },
                Data = callbackData,
                Message = new Message
                {
                    Id = callbackMessageId,
                    Chat = new Chat { Id = chatId, Type = ChatType.Private },
                    Date = DateTime.UtcNow
                }
            }
        };
    }
}
