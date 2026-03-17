using FluentValidation;
using MyMoneyTrackingBot.Api.Models.Requests;

namespace MyMoneyTrackingBot.Api.Validators;

public sealed class AddBudgetMemberRequestValidator : AbstractValidator<AddBudgetMemberRequest>
{
    public AddBudgetMemberRequestValidator()
    {
        RuleFor(x => x.RequestingTelegramUserId)
            .NotEqual(0)
            .WithMessage("RequestingTelegramUserId must be a non-zero value.");

        RuleFor(x => x.InvitedTelegramUserId)
            .NotEqual(0)
            .WithMessage("InvitedTelegramUserId must be a non-zero value.");

        RuleFor(x => x.InvitedTelegramUserId)
            .NotEqual(x => x.RequestingTelegramUserId)
            .WithMessage("Cannot add yourself as a budget member.");
    }
}
