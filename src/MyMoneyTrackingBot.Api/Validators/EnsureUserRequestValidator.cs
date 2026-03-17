using FluentValidation;
using MyMoneyTrackingBot.Api.Models.Requests;

namespace MyMoneyTrackingBot.Api.Validators;

public sealed class EnsureUserRequestValidator : AbstractValidator<EnsureUserRequest>
{
    public EnsureUserRequestValidator()
    {
        RuleFor(x => x.TelegramUserId)
            .NotEqual(0)
            .WithMessage("TelegramUserId must be a non-zero value.");
    }
}
