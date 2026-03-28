using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MyMoneyTrackingBot.Bot.ApiClient.Models;

namespace MyMoneyTrackingBot.Bot.ApiClient;

public sealed class HttpApiClient : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient httpClient;

    public HttpApiClient(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    public async Task<UserResponse> EnsureUser(
        EnsureUserRequest request,
        CancellationToken ct = default)
    {
        var response = await this.httpClient.PostAsJsonAsync(
            requestUri: "users/ensure",
            value: request,
            options: JsonOptions,
            cancellationToken: ct);

        return await ReadResponse<UserResponse>(
            response: response,
            ct: ct);
    }

    public async Task<PurchaseResponse> RecordPurchase(
        RecordPurchaseRequest request,
        CancellationToken ct = default)
    {
        var response = await this.httpClient.PostAsJsonAsync(
            requestUri: "purchases",
            value: request,
            options: JsonOptions,
            cancellationToken: ct);

        return await ReadResponse<PurchaseResponse>(
            response: response,
            ct: ct);
    }

    public async Task<DeletePurchasesResponse> DeletePurchaseByMessage(
        DeletePurchaseByMessageRequest request,
        CancellationToken ct = default)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Delete, "purchases/by-message")
        {
            Content = JsonContent.Create(
                inputValue: request,
                options: JsonOptions)
        };

        var response = await this.httpClient.SendAsync(
            request: httpRequest,
            cancellationToken: ct);

        return await ReadResponse<DeletePurchasesResponse>(
            response: response,
            ct: ct);
    }

    public async Task DeletePurchaseById(
        Guid purchaseId,
        long requestingTelegramUserId,
        CancellationToken ct = default)
    {
        var response = await this.httpClient.DeleteAsync(
            requestUri: $"purchases/{purchaseId}?requestingTelegramUserId={requestingTelegramUserId}",
            cancellationToken: ct);

        await EnsureSuccess(
            response: response,
            ct: ct);
    }

    public async Task<BudgetResponse> CreateBudget(
        CreateBudgetRequest request,
        CancellationToken ct = default)
    {
        var response = await this.httpClient.PostAsJsonAsync(
            requestUri: "budgets",
            value: request,
            options: JsonOptions,
            cancellationToken: ct);

        return await ReadResponse<BudgetResponse>(
            response: response,
            ct: ct);
    }

    public async Task<BudgetSummaryResponse> GetBudgetSummary(
        Guid budgetId,
        long requestingTelegramUserId,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default)
    {
        var url = $"budgets/{budgetId}/summary?requestingTelegramUserId={requestingTelegramUserId}";

        if (from.HasValue)
            url += $"&from={from.Value:yyyy-MM-dd}";

        if (to.HasValue)
            url += $"&to={to.Value:yyyy-MM-dd}";

        var response = await this.httpClient.GetAsync(
            requestUri: url,
            cancellationToken: ct);

        return await ReadResponse<BudgetSummaryResponse>(
            response: response,
            ct: ct);
    }

    public async Task SetActiveBudget(
        long telegramChatId,
        SetActiveBudgetRequest request,
        CancellationToken ct = default)
    {
        var httpRequest = new HttpRequestMessage(
            HttpMethod.Put,
            $"chats/{telegramChatId}/active-budget")
        {
            Content = JsonContent.Create(
                inputValue: request,
                options: JsonOptions)
        };

        var response = await this.httpClient.SendAsync(
            request: httpRequest,
            cancellationToken: ct);

        await EnsureSuccess(
            response: response,
            ct: ct);
    }

    public async Task<IReadOnlyList<BudgetResponse>> GetUserBudgets(
        long telegramUserId,
        CancellationToken ct = default)
    {
        var response = await this.httpClient.GetAsync(
            requestUri: $"budgets?requestingTelegramUserId={telegramUserId}",
            cancellationToken: ct);

        return await ReadResponse<List<BudgetResponse>>(
            response: response,
            ct: ct);
    }

    public async Task SetUserDefaultCurrency(
        long telegramUserId,
        SetUserDefaultCurrencyRequest request,
        CancellationToken ct = default)
    {
        var httpRequest = new HttpRequestMessage(
            HttpMethod.Put,
            $"users/{telegramUserId}/default-currency")
        {
            Content = JsonContent.Create(
                inputValue: request,
                options: JsonOptions)
        };

        var response = await this.httpClient.SendAsync(
            request: httpRequest,
            cancellationToken: ct);

        await EnsureSuccess(
            response: response,
            ct: ct);
    }

    private static async Task<T> ReadResponse<T>(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        await EnsureSuccess(
            response: response,
            ct: ct);

        var result = await response.Content.ReadFromJsonAsync<T>(
            options: JsonOptions,
            cancellationToken: ct);

        return result!;
    }

    private static async Task EnsureSuccess(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(ct);
        var statusCode = (int)response.StatusCode;

        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => $"Bad request: {body}",
            HttpStatusCode.Unauthorized => "Unauthorized. Check the API key.",
            HttpStatusCode.Forbidden => "Forbidden. You do not have permission.",
            HttpStatusCode.NotFound => "Resource not found.",
            HttpStatusCode.Conflict => "Conflict. The resource already exists.",
            _ => $"API error {statusCode}: {body}"
        };

        throw new ApiException(
            statusCode: statusCode,
            message: message);
    }
}
