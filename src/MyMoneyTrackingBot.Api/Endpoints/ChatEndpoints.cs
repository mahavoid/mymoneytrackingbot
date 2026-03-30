using Optional;
using MyMoneyTrackingBot.Api.Models.Requests;
using MyMoneyTrackingBot.Application.Abstractions;

namespace MyMoneyTrackingBot.Api.Endpoints;

internal static class ChatEndpoints
{
    internal static void MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/chats")
            .WithTags("Chats")
            .RequireAuthorization();

        group.MapPut("/{telegramChatId:long}/active-budget", async (
            long telegramChatId,
            SetActiveBudgetRequest request,
            IBudgetService budgetService,
            CancellationToken ct) =>
        {
            await budgetService.SetActiveBudgetForChat(
                telegramChatId: telegramChatId,
                budgetId: request.BudgetId,
                requestingTelegramUserId: request.RequestingTelegramUserId,
                isGroup: request.IsGroup,
                title: request.Title is not null ? request.Title.Some() : Option.None<string>(),
                ct: ct);

            return Results.NoContent();
        })
        .AddEndpointFilter<ValidationFilter<SetActiveBudgetRequest>>()
        .WithName("SetActiveBudget")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
