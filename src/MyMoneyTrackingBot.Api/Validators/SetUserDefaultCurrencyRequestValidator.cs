using FluentValidation;
using MyMoneyTrackingBot.Api.Models.Requests;

namespace MyMoneyTrackingBot.Api.Validators;

public sealed class SetUserDefaultCurrencyRequestValidator : AbstractValidator<SetUserDefaultCurrencyRequest>
{
    public SetUserDefaultCurrencyRequestValidator()
    {
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a 3-letter uppercase ISO code.");
    }
}
