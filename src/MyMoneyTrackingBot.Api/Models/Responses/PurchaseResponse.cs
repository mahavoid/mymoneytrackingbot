using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Api.Models.Responses;

public sealed record PurchaseResponse(
    Guid Id,
    Guid BudgetId,
    Guid UserId,
    Guid ChatId,
    Guid CategoryId,
    string CategoryName,
    decimal Amount,
    string Currency,
    string Label,
    string? Comment,
    decimal? OriginalAmount,
    string? OriginalCurrency,
    long TelegramMessageId,
    DateTimeOffset CreatedAt)
{
    public static PurchaseResponse From(PurchaseDto dto) =>
        new(
            Id: dto.Id,
            BudgetId: dto.BudgetId,
            UserId: dto.UserId,
            ChatId: dto.ChatId,
            CategoryId: dto.CategoryId,
            CategoryName: dto.CategoryName,
            Amount: dto.Amount,
            Currency: dto.Currency,
            Label: dto.Label,
            Comment: dto.Comment.Match(
                some: v => (string?)v,
                none: () => null),
            OriginalAmount: dto.OriginalAmount.Match(
                some: v => (decimal?)v,
                none: () => null),
            OriginalCurrency: dto.OriginalCurrency.Match(
                some: v => (string?)v,
                none: () => null),
            TelegramMessageId: dto.TelegramMessageId,
            CreatedAt: dto.CreatedAt);
}
