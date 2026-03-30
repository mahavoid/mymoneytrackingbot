using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using MyMoneyTrackingBot.Bot.ApiClient;
using MyMoneyTrackingBot.Bot.ApiClient.Models;

namespace MyMoneyTrackingBot.Bot.Tests.ApiClient;

public sealed partial class HttpApiClientTests
{
    private readonly FakeHttpMessageHandler handler = new();
    private readonly HttpApiClient sut;

    private static readonly Guid BudgetId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid PurchaseId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid CategoryId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public HttpApiClientTests()
    {
        var httpClient = new HttpClient(this.handler)
        {
            BaseAddress = new Uri("https://api.test/")
        };

        this.sut = new HttpApiClient(httpClient);
    }

    // -------------------------------------------------------------------------
    // EnsureUser
    // -------------------------------------------------------------------------

    [Fact]
    public async Task EnsureUser_SendsPostToCorrectEndpoint()
    {
        // Arrange
        var request = new EnsureUserRequest(
            TelegramUserId: 100L,
            TelegramUsername: "alice",
            PersonalChatId: 999L);

        this.handler.NextResponse = OkJson(new
        {
            id = UserId,
            telegramUserId = 100L,
            telegramUsername = "alice",
            personalChatId = 999L,
            createdAt = DateTimeOffset.UtcNow
        });

        // Act
        var result = await this.sut.EnsureUser(request: request);

        // Assert
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Post);
        this.handler.LastRequest.RequestUri!.PathAndQuery.Should().Be("/users/ensure");
        result.TelegramUserId.Should().Be(100L);
        result.TelegramUsername.Should().Be("alice");
    }

    [Fact]
    public async Task EnsureUser_SerializesRequestBodyAsCamelCase()
    {
        // Arrange
        var request = new EnsureUserRequest(
            TelegramUserId: 100L,
            TelegramUsername: "alice",
            PersonalChatId: 999L);

        this.handler.NextResponse = OkJson(new
        {
            id = UserId,
            telegramUserId = 100L,
            telegramUsername = "alice",
            personalChatId = 999L,
            createdAt = DateTimeOffset.UtcNow
        });

        // Act
        await this.sut.EnsureUser(request: request);
        var body = await this.handler.LastRequest!.Content!.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);

        // Assert
        doc.RootElement.TryGetProperty("telegramUserId", out _).Should().BeTrue();
        doc.RootElement.TryGetProperty("TelegramUserId", out _).Should().BeFalse();
    }

    // -------------------------------------------------------------------------
    // RecordPurchase
    // -------------------------------------------------------------------------

    [Fact]
    public async Task RecordPurchase_SendsPostToCorrectEndpointAndReturnsResponse()
    {
        // Arrange
        var request = new RecordPurchaseRequest(
            TelegramUserId: 100L,
            TelegramChatId: 999L,
            IsGroup: false,
            ChatTitle: null,
            Amount: 500m,
            Label: "groceries",
            Comment: null,
            Currency: null,
            TelegramMessageId: 42L);

        this.handler.NextResponse = OkJson(new
        {
            id = PurchaseId,
            budgetId = BudgetId,
            userId = UserId,
            chatId = Guid.NewGuid(),
            categoryId = CategoryId,
            categoryName = "Food",
            amount = 500m,
            currency = "EUR",
            label = "groceries",
            comment = (string?)null,
            telegramMessageId = 42L,
            createdAt = DateTimeOffset.UtcNow
        });

        // Act
        var result = await this.sut.RecordPurchase(request: request);

        // Assert
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Post);
        this.handler.LastRequest.RequestUri!.PathAndQuery.Should().Be("/purchases");
        result.Amount.Should().Be(500m);
        result.Label.Should().Be("groceries");
        result.CategoryName.Should().Be("Food");
    }

    // -------------------------------------------------------------------------
    // DeletePurchaseByMessage
    // -------------------------------------------------------------------------

    [Fact]
    public async Task DeletePurchaseByMessage_SendsDeleteWithBodyToCorrectEndpoint()
    {
        // Arrange
        var request = new DeletePurchaseByMessageRequest(
            TelegramChatId: 999L,
            ReferencedMessageId: 42L,
            RequestingTelegramUserId: 100L,
            IsAdmin: false);

        this.handler.NextResponse = OkJson(new
        {
            deletedPurchases = new[]
            {
                new
                {
                    id = Guid.NewGuid(),
                    budgetId = Guid.NewGuid(),
                    userId = Guid.NewGuid(),
                    chatId = Guid.NewGuid(),
                    categoryId = Guid.NewGuid(),
                    categoryName = "Food",
                    amount = 50m,
                    currency = "EUR",
                    label = "groceries",
                    comment = (string?)null,
                    originalAmount = (decimal?)null,
                    originalCurrency = (string?)null,
                    telegramMessageId = 42L,
                    createdAt = DateTimeOffset.UtcNow
                },
                new
                {
                    id = Guid.NewGuid(),
                    budgetId = Guid.NewGuid(),
                    userId = Guid.NewGuid(),
                    chatId = Guid.NewGuid(),
                    categoryId = Guid.NewGuid(),
                    categoryName = "Food",
                    amount = 30m,
                    currency = "EUR",
                    label = "coffee",
                    comment = (string?)null,
                    originalAmount = (decimal?)null,
                    originalCurrency = (string?)null,
                    telegramMessageId = 42L,
                    createdAt = DateTimeOffset.UtcNow
                }
            }
        });

        // Act
        var result = await this.sut.DeletePurchaseByMessage(request: request);

        // Assert
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Delete);
        this.handler.LastRequest.RequestUri!.PathAndQuery.Should().Be("/purchases/by-message");
        this.handler.LastRequest.Content.Should().NotBeNull();
        result.DeletedCount.Should().Be(2);
        result.DeletedPurchases.Should().HaveCount(2);
    }

    // -------------------------------------------------------------------------
    // DeletePurchaseById
    // -------------------------------------------------------------------------

    [Fact]
    public async Task DeletePurchaseById_SendsDeleteWithQueryStringParameters()
    {
        // Arrange
        this.handler.NextResponse = new HttpResponseMessage(HttpStatusCode.NoContent);

        // Act
        await this.sut.DeletePurchaseById(
            purchaseId: PurchaseId,
            requestingTelegramUserId: 100L);

        // Assert
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Delete);
        this.handler.LastRequest.RequestUri!.PathAndQuery
            .Should().Be($"/purchases/{PurchaseId}?requestingTelegramUserId=100");
        this.handler.LastRequest.Content.Should().BeNull();
    }

    // -------------------------------------------------------------------------
    // CreateBudget
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CreateBudget_SendsPostToCorrectEndpointAndReturnsResponse()
    {
        // Arrange
        var request = new CreateBudgetRequest(
            TelegramUserId: 100L,
            Name: "Family",
            Currency: "EUR",
            IsPersonal: false);

        this.handler.NextResponse = OkJson(new
        {
            id = BudgetId,
            name = "Family",
            ownerId = UserId,
            currency = "EUR",
            createdAt = DateTimeOffset.UtcNow
        });

        // Act
        var result = await this.sut.CreateBudget(request: request);

        // Assert
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Post);
        this.handler.LastRequest.RequestUri!.PathAndQuery.Should().Be("/budgets");
        result.Name.Should().Be("Family");
        result.Currency.Should().Be("EUR");
    }

    // -------------------------------------------------------------------------
    // GetBudgetSummary
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetBudgetSummary_WithoutDateRange_SendsGetWithRequiredQueryParameter()
    {
        // Arrange
        this.handler.NextResponse = OkJson(new
        {
            budgetId = BudgetId,
            currency = "EUR",
            totalAmount = 1500m,
            from = (DateOnly?)null,
            to = (DateOnly?)null,
            categories = Array.Empty<object>()
        });

        // Act
        var result = await this.sut.GetBudgetSummary(
            budgetId: BudgetId,
            requestingTelegramUserId: 100L);

        // Assert
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Get);
        var uri = this.handler.LastRequest.RequestUri!.PathAndQuery;
        uri.Should().StartWith($"/budgets/{BudgetId}/summary");
        uri.Should().Contain("requestingTelegramUserId=100");
        result.TotalAmount.Should().Be(1500m);
    }

    [Fact]
    public async Task GetBudgetSummary_WithDateRange_IncludesFromAndToInQueryString()
    {
        // Arrange
        this.handler.NextResponse = OkJson(new
        {
            budgetId = BudgetId,
            currency = "EUR",
            totalAmount = 800m,
            from = "2026-03-01",
            to = "2026-03-31",
            categories = Array.Empty<object>()
        });

        var from = new DateOnly(2026, 3, 1);
        var to = new DateOnly(2026, 3, 31);

        // Act
        await this.sut.GetBudgetSummary(
            budgetId: BudgetId,
            requestingTelegramUserId: 100L,
            from: from,
            to: to);

        // Assert
        var uri = this.handler.LastRequest!.RequestUri!.PathAndQuery;
        uri.Should().Contain("from=2026-03-01");
        uri.Should().Contain("to=2026-03-31");
    }

    // -------------------------------------------------------------------------
    // SetActiveBudget
    // -------------------------------------------------------------------------

    [Fact]
    public async Task SetActiveBudget_SendsPutWithBodyToCorrectEndpointAndCompletesWithoutThrow()
    {
        // Arrange
        var request = new SetActiveBudgetRequest(
            BudgetId: BudgetId,
            RequestingTelegramUserId: 100L,
            IsGroup: true,
            Title: "Test Group");

        this.handler.NextResponse = new HttpResponseMessage(HttpStatusCode.NoContent);

        // Act
        var act = () => this.sut.SetActiveBudget(
            telegramChatId: 999L,
            request: request);

        // Assert
        await act.Should().NotThrowAsync();
        this.handler.LastRequest!.Method.Should().Be(HttpMethod.Put);
        this.handler.LastRequest.RequestUri!.PathAndQuery
            .Should().Be("/chats/999/active-budget");
        this.handler.LastRequest.Content.Should().NotBeNull();
    }

    // -------------------------------------------------------------------------
    // Error mapping — all status codes
    // -------------------------------------------------------------------------

    [Fact]
    public async Task EnsureUser_ApiReturns400_ThrowsApiExceptionWithBadRequestMessage()
    {
        // Arrange
        this.handler.NextResponse = ErrorResponse(
            statusCode: HttpStatusCode.BadRequest,
            body: "Validation failed");

        // Act
        var act = () => this.sut.EnsureUser(
            request: new EnsureUserRequest(
                TelegramUserId: 100L,
                TelegramUsername: null,
                PersonalChatId: null));

        // Assert
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(400);
        ex.Which.Message.Should().Contain("Bad request");
        ex.Which.Message.Should().Contain("Validation failed");
    }

    [Fact]
    public async Task EnsureUser_ApiReturns401_ThrowsApiExceptionWithUnauthorizedMessage()
    {
        // Arrange
        this.handler.NextResponse = ErrorResponse(HttpStatusCode.Unauthorized);

        // Act
        var act = () => this.sut.EnsureUser(
            request: new EnsureUserRequest(
                TelegramUserId: 100L,
                TelegramUsername: null,
                PersonalChatId: null));

        // Assert
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(401);
        ex.Which.Message.Should().Contain("Unauthorized");
    }

    [Fact]
    public async Task EnsureUser_ApiReturns403_ThrowsApiExceptionWithForbiddenMessage()
    {
        // Arrange
        this.handler.NextResponse = ErrorResponse(HttpStatusCode.Forbidden);

        // Act
        var act = () => this.sut.EnsureUser(
            request: new EnsureUserRequest(
                TelegramUserId: 100L,
                TelegramUsername: null,
                PersonalChatId: null));

        // Assert
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(403);
        ex.Which.Message.Should().Contain("Forbidden");
    }

    [Fact]
    public async Task EnsureUser_ApiReturns404_ThrowsApiExceptionWithNotFoundMessage()
    {
        // Arrange
        this.handler.NextResponse = ErrorResponse(HttpStatusCode.NotFound);

        // Act
        var act = () => this.sut.EnsureUser(
            request: new EnsureUserRequest(
                TelegramUserId: 100L,
                TelegramUsername: null,
                PersonalChatId: null));

        // Assert
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(404);
        ex.Which.Message.Should().Contain("not found");
    }

    [Fact]
    public async Task EnsureUser_ApiReturns409_ThrowsApiExceptionWithConflictMessage()
    {
        // Arrange
        this.handler.NextResponse = ErrorResponse(HttpStatusCode.Conflict);

        // Act
        var act = () => this.sut.EnsureUser(
            request: new EnsureUserRequest(
                TelegramUserId: 100L,
                TelegramUsername: null,
                PersonalChatId: null));

        // Assert
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
        ex.Which.Message.Should().Contain("already exists");
    }

    [Fact]
    public async Task EnsureUser_ApiReturns500_ThrowsApiExceptionWithGenericMessage()
    {
        // Arrange
        this.handler.NextResponse = ErrorResponse(
            statusCode: HttpStatusCode.InternalServerError,
            body: "Internal error");

        // Act
        var act = () => this.sut.EnsureUser(
            request: new EnsureUserRequest(
                TelegramUserId: 100L,
                TelegramUsername: null,
                PersonalChatId: null));

        // Assert
        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(500);
        ex.Which.Message.Should().Contain("API error 500");
        ex.Which.Message.Should().Contain("Internal error");
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static HttpResponseMessage OkJson(object body)
    {
        var json = JsonSerializer.Serialize(body);
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                content: json,
                encoding: Encoding.UTF8,
                mediaType: "application/json")
        };
    }

    private static HttpResponseMessage ErrorResponse(
        HttpStatusCode statusCode,
        string body = "error")
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(
                content: body,
                encoding: Encoding.UTF8,
                mediaType: "text/plain")
        };
    }
}
