using Optional;
using MyMoneyTrackingBot.Api.Models.Requests;
using MyMoneyTrackingBot.Api.Models.Responses;
using MyMoneyTrackingBot.Application.Abstractions;

namespace MyMoneyTrackingBot.Api.Endpoints;

internal static class BudgetEndpoints
{
    internal static void MapBudgetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/budgets")
            .WithTags("Budgets")
            .RequireAuthorization();

        group.MapGet("/", async (
            long requestingTelegramUserId,
            IBudgetService budgetService,
            CancellationToken ct) =>
        {
            var budgets = await budgetService.GetBudgetsForUser(
                telegramUserId: requestingTelegramUserId,
                ct: ct);

            return Results.Ok(budgets.Select(BudgetResponse.From).ToList());
        })
        .WithName("GetUserBudgets")
        .Produces<List<BudgetResponse>>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            CreateBudgetRequest request,
            IBudgetService budgetService,
            CancellationToken ct) =>
        {
            var dto = await budgetService.CreateBudget(
                telegramUserId: request.TelegramUserId,
                name: request.Name,
                currency: request.Currency,
                isPersonal: request.IsPersonal,
                ct: ct);

            return Results.Created($"/budgets/{dto.Id}", BudgetResponse.From(dto));
        })
        .AddEndpointFilter<ValidationFilter<CreateBudgetRequest>>()
        .WithName("CreateBudget")
        .Produces<BudgetResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/summary", async (
            Guid id,
            long requestingTelegramUserId,
            DateOnly? from,
            DateOnly? to,
            IBudgetService budgetService,
            CancellationToken ct) =>
        {
            var dto = await budgetService.GetBudgetSummary(
                budgetId: id,
                requestingTelegramUserId: requestingTelegramUserId,
                from: from.HasValue ? from.Value.Some() : Option.None<DateOnly>(),
                to: to.HasValue ? to.Value.Some() : Option.None<DateOnly>(),
                ct: ct);

            return Results.Ok(BudgetSummaryResponse.MapFrom(dto));
        })
        .WithName("GetBudgetSummary")
        .Produces<BudgetSummaryResponse>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

    }
}
