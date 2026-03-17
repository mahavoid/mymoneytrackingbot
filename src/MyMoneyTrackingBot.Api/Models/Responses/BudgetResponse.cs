using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Api.Models.Responses;

public sealed record BudgetResponse(
    Guid Id,
    string Name,
    Guid OwnerId,
    string Currency,
    DateTimeOffset CreatedAt)
{
    public static BudgetResponse From(BudgetDto dto) =>
        new(
            Id: dto.Id,
            Name: dto.Name,
            OwnerId: dto.OwnerId,
            Currency: dto.Currency,
            CreatedAt: dto.CreatedAt);
}
