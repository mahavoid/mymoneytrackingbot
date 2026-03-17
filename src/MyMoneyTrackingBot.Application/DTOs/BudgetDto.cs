using System.Diagnostics.CodeAnalysis;

namespace MyMoneyTrackingBot.Application.DTOs;

[ExcludeFromCodeCoverage]
public sealed record BudgetDto(
    Guid Id,
    string Name,
    Guid OwnerId,
    string Currency,
    DateTimeOffset CreatedAt);
