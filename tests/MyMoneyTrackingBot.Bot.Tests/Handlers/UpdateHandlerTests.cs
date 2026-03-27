using FluentAssertions;
using Microsoft.Extensions.Logging;
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;
using MyMoneyTrackingBot.Bot.Handlers;
using MyMoneyTrackingBot.Bot.MessageParsing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace MyMoneyTrackingBot.Bot.Tests.Handlers;

public sealed class UpdateHandlerTests
{
    private readonly IApiClient apiClient = Substitute.For<IApiClient>();
    private readonly ITelegramBotClient botClient = Substitute.For<ITelegramBotClient>();
    private readonly ILogger<UpdateHandler> logger = Substitute.For<ILogger<UpdateHandler>>();
    private readonly RegexMessageParser parser = new();
    private readonly UpdateHandler sut;

    private static readonly UserResponse DefaultUserResponse = new(
        Id: Guid.NewGuid(),
        TelegramUserId: 100L,
        TelegramUsername: "testuser",
        PersonalChatId: 999L,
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
        this.sut = new UpdateHandler(
            apiClient: this.apiClient,
            botClient: this.botClient,
            parser: this.parser,
            logger: this.logger);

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
    public async Task Handle_DeleteCommandWithReply_CallsDeletePurchaseByMessage()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(new DeletePurchasesResponse(DeletedCount: 1));

        var update = BuildUpdateWithReply(
            userId: 100L,
            chatId: 999L,
            chatType: ChatType.Private,
            text: "/delete",
            referencedMessageId: 42);

        await this.sut.Handle(
            update: update,
            ct: CancellationToken.None);

        await this.apiClient
            .Received(1)
            .DeletePurchaseByMessage(
                request: Arg.Is<DeletePurchaseByMessageRequest>(
                    r => r.TelegramChatId == 999L
                      && r.ReferencedMessageId == 42L
                      && r.RequestingTelegramUserId == 100L),
                ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandWithSinglePurchase_RepliesWithSingularMessage()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(new DeletePurchasesResponse(DeletedCount: 1));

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
                    r => r.Text == "🗑 Purchase deleted."),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandWithMultiplePurchases_RepliesWithPluralMessage()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(new DeletePurchasesResponse(DeletedCount: 3));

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
                    r => r.Text == "🗑 3 purchases deleted."),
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
                    r => r.Text.Contains("only delete your own")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandReturnsNotFound_RepliesWithNotFoundError()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                statusCode: 404,
                message: "Not Found"));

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
                    r => r.Text.Contains("No purchases found")),
                cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DeleteCommandReturnsServerError_RepliesWithGenericError()
    {
        this.apiClient
            .DeletePurchaseByMessage(
                request: Arg.Any<DeletePurchaseByMessageRequest>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                statusCode: 500,
                message: "Internal Server Error"));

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
                    r => r.Text.Contains("Something went wrong")),
                cancellationToken: Arg.Any<CancellationToken>());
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
}
