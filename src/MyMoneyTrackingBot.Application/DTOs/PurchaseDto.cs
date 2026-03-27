using System.Diagnostics.CodeAnalysis;
using Optional;

namespace MyMoneyTrackingBot.Application.DTOs;

[ExcludeFromCodeCoverage]
public sealed record PurchaseDto(
    Guid Id,
    Guid BudgetId,
    Guid UserId,
    Guid ChatId,
    Guid CategoryId,
    string CategoryName,
    decimal Amount,
    string Currency,
    string Label,
    Option<string> Comment,
    Option<decimal> OriginalAmount,
    Option<string> OriginalCurrency,
    long TelegramMessageId,
    DateTimeOffset CreatedAt);
