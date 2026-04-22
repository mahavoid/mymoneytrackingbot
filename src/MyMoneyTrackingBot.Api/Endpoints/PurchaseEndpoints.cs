using Microsoft.AspNetCore.Mvc;
using Optional;
using MyMoneyTrackingBot.Api.Models.Requests;
using MyMoneyTrackingBot.Api.Models.Responses;
using MyMoneyTrackingBot.Application.Abstractions;

namespace MyMoneyTrackingBot.Api.Endpoints;

internal static class PurchaseEndpoints
{
    internal static void MapPurchaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/purchases")
            .WithTags("Purchases")
            .RequireAuthorization();

        group.MapPost("/", async (
            RecordPurchaseRequest request,
            IPurchaseService purchaseService,
            CancellationToken ct) =>
        {
            var dto = await purchaseService.RecordPurchase(
                telegramUserId: request.TelegramUserId,
                telegramChatId: request.TelegramChatId,
                isGroup: request.IsGroup,
                chatTitle: request.ChatTitle is not null
                    ? request.ChatTitle.Some()
                    : Option.None<string>(),
                amount: request.Amount,
                label: request.Label,
                comment: request.Comment is not null
                    ? request.Comment.Some()
                    : Option.None<string>(),
                currency: request.Currency is not null
                    ? request.Currency.ToUpperInvariant().Some()
                    : Option.None<string>(),
                telegramMessageId: request.TelegramMessageId,
                ct: ct);

            return Results.Created($"/purchases/{dto.Id}", PurchaseResponse.From(dto));
        })
        .AddEndpointFilter<ValidationFilter<RecordPurchaseRequest>>()
        .WithName("RecordPurchase")
        .Produces<PurchaseResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/by-message", async (
            [FromBody] DeletePurchaseByMessageRequest request,
            IPurchaseService purchaseService,
            CancellationToken ct) =>
        {
            var deletedPurchases = await purchaseService.DeletePurchaseByMessage(
                telegramChatId: request.TelegramChatId,
                referencedMessageId: request.ReferencedMessageId,
                requestingTelegramUserId: request.RequestingTelegramUserId,
                isAdmin: request.IsAdmin,
                ct: ct);

            return Results.Ok(new DeletePurchasesResponse(
                DeletedPurchases: deletedPurchases.Select(PurchaseResponse.From).ToList()));
        })
        .AddEndpointFilter<ValidationFilter<DeletePurchaseByMessageRequest>>()
        .WithName("DeletePurchaseByMessage")
        .Produces<DeletePurchasesResponse>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        // Non-MVP: deferred to Phase 5
        group.MapDelete("/{id:guid}", (Guid id, long requestingTelegramUserId) =>
            Results.StatusCode(StatusCodes.Status501NotImplemented))
        .WithName("DeletePurchaseById")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
