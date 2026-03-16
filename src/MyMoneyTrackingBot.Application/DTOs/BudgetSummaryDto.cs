using System.Diagnostics.CodeAnalysis;
using Optional;

namespace MyMoneyTrackingBot.Application.DTOs;

[ExcludeFromCodeCoverage]
public sealed record BudgetSummaryDto(
    Guid BudgetId,
    string Currency,
    decimal TotalAmount,
    Option<DateOnly> From,
    Option<DateOnly> To,
    IReadOnlyList<CategorySummaryDto> Categories);

[ExcludeFromCodeCoverage]
public sealed record CategorySummaryDto(
    Guid CategoryId,
    string CategoryName,
    decimal TotalAmount,
    int PurchaseCount);
