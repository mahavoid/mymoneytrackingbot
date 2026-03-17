using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Api.Models.Responses;

public sealed record BudgetSummaryResponse(
    Guid BudgetId,
    string Currency,
    decimal TotalAmount,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<CategorySummaryResponse> Categories)
{
    public static BudgetSummaryResponse MapFrom(BudgetSummaryDto dto) =>
        new(
            BudgetId: dto.BudgetId,
            Currency: dto.Currency,
            TotalAmount: dto.TotalAmount,
            From: dto.From.Match(
                some: v => (DateOnly?)v,
                none: () => null),
            To: dto.To.Match(
                some: v => (DateOnly?)v,
                none: () => null),
            Categories: dto.Categories
                .Select(c => new CategorySummaryResponse(
                    CategoryId: c.CategoryId,
                    CategoryName: c.CategoryName,
                    TotalAmount: c.TotalAmount,
                    PurchaseCount: c.PurchaseCount))
                .ToList());
}

public sealed record CategorySummaryResponse(
    Guid CategoryId,
    string CategoryName,
    decimal TotalAmount,
    int PurchaseCount);
