namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record CategorySummaryResponse(
    Guid CategoryId,
    string CategoryName,
    decimal TotalAmount,
    int PurchaseCount);

public sealed record BudgetSummaryResponse(
    Guid BudgetId,
    string Currency,
    decimal TotalAmount,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<CategorySummaryResponse> Categories);
