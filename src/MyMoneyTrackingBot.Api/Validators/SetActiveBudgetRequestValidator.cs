using FluentValidation;
using MyMoneyTrackingBot.Api.Models.Requests;

namespace MyMoneyTrackingBot.Api.Validators;

public sealed class SetActiveBudgetRequestValidator : AbstractValidator<SetActiveBudgetRequest>
{
    public SetActiveBudgetRequestValidator()
    {
        RuleFor(x => x.BudgetId)
            .NotEqual(Guid.Empty)
            .WithMessage("BudgetId must not be empty.");

        RuleFor(x => x.RequestingTelegramUserId)
            .NotEqual(0)
            .WithMessage("RequestingTelegramUserId must be a non-zero value.");
    }
}
