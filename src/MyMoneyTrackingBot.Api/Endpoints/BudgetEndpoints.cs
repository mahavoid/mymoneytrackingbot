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

        group.MapPost("/", async (
            CreateBudgetRequest request,
            IBudgetService budgetService,
            CancellationToken ct) =>
        {
            var dto = await budgetService.CreateBudget(
                telegramUserId: request.TelegramUserId,
                name: request.Name,
                currency: request.Currency,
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

        group.MapPost("/{id:guid}/members", async (
            Guid id,
            AddBudgetMemberRequest request,
            IBudgetService budgetService,
            CancellationToken ct) =>
        {
            await budgetService.AddMember(
                budgetId: id,
                invitedTelegramUserId: request.InvitedTelegramUserId,
                requestingTelegramUserId: request.RequestingTelegramUserId,
                ct: ct);

            return Results.NoContent();
        })
        .AddEndpointFilter<ValidationFilter<AddBudgetMemberRequest>>()
        .WithName("AddBudgetMember")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
