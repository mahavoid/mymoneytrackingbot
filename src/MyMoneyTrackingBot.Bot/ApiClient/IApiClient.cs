using MyMoneyTrackingBot.Bot.ApiClient.Models;

namespace MyMoneyTrackingBot.Bot.ApiClient;

public interface IApiClient
{
    Task<UserResponse> EnsureUser(
        EnsureUserRequest request,
        CancellationToken ct = default);

    Task<PurchaseResponse> RecordPurchase(
        RecordPurchaseRequest request,
        CancellationToken ct = default);

    Task<DeletePurchasesResponse> DeletePurchaseByMessage(
        DeletePurchaseByMessageRequest request,
        CancellationToken ct = default);

    Task DeletePurchaseById(
        Guid purchaseId,
        long requestingTelegramUserId,
        CancellationToken ct = default);

    Task<BudgetResponse> CreateBudget(
        CreateBudgetRequest request,
        CancellationToken ct = default);

    Task<BudgetSummaryResponse> GetBudgetSummary(
        Guid budgetId,
        long requestingTelegramUserId,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default);

    Task AddBudgetMember(
        Guid budgetId,
        AddBudgetMemberRequest request,
        CancellationToken ct = default);

    Task SetActiveBudget(
        long telegramChatId,
        SetActiveBudgetRequest request,
        CancellationToken ct = default);
}
