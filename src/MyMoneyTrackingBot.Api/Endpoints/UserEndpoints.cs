using Optional;
using MyMoneyTrackingBot.Api.Models.Requests;
using MyMoneyTrackingBot.Api.Models.Responses;
using MyMoneyTrackingBot.Application.Abstractions;

namespace MyMoneyTrackingBot.Api.Endpoints;

internal static class UserEndpoints
{
    internal static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users")
            .WithTags("Users")
            .RequireAuthorization();

        group.MapPost("/ensure", async (
            EnsureUserRequest request,
            IUserService userService,
            CancellationToken ct) =>
        {
            var dto = await userService.EnsureUserExists(
                telegramUserId: request.TelegramUserId,
                telegramUsername: request.TelegramUsername is not null
                    ? request.TelegramUsername.Some()
                    : Option.None<string>(),
                personalChatId: request.PersonalChatId.HasValue
                    ? request.PersonalChatId.Value.Some()
                    : Option.None<long>(),
                ct: ct);

            return Results.Ok(UserResponse.From(dto));
        })
        .AddEndpointFilter<ValidationFilter<EnsureUserRequest>>()
        .WithName("EnsureUser")
        .Produces<UserResponse>()
        .Produces<UserResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPut("/{telegramUserId}/default-currency", async (
            long telegramUserId,
            SetUserDefaultCurrencyRequest request,
            IUserService userService,
            CancellationToken ct) =>
        {
            await userService.SetDefaultCurrency(
                telegramUserId: telegramUserId,
                currency: request.Currency,
                ct: ct);

            return Results.NoContent();
        })
        .AddEndpointFilter<ValidationFilter<SetUserDefaultCurrencyRequest>>()
        .WithName("SetUserDefaultCurrency")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
