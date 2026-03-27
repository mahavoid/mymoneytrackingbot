using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MyMoneyTrackingBot.Application.Exceptions;

namespace MyMoneyTrackingBot.Api.Exceptions;

internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> logger;
    private readonly IProblemDetailsService problemDetailsService;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        this.logger = logger;
        this.problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            UserNotFoundException => (StatusCodes.Status404NotFound, "User not found."),
            BudgetNotFoundException => (StatusCodes.Status404NotFound, "Budget not found."),
            PurchaseNotFoundException => (StatusCodes.Status404NotFound, "Purchase not found."),
            ChatNotFoundException => (StatusCodes.Status404NotFound, "Chat not found."),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden."),
            AlreadyMemberException => (StatusCodes.Status409Conflict, "Already a member."),
            GroupChatNoBudgetException => (StatusCodes.Status422UnprocessableEntity, "Group chat has no budget."),
            BudgetTypeMismatchException => (StatusCodes.Status422UnprocessableEntity, "Budget type mismatch."),
            UnsupportedCurrencyException ex => (StatusCodes.Status422UnprocessableEntity, ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            this.logger.LogError(exception, "Unhandled exception.");
        }
        else
        {
            this.logger.LogWarning(exception, "Application exception: {Message}", exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        return await this.problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Title = title,
                Detail = exception.Message,
                Status = statusCode
            },
            Exception = exception
        });
    }
}
