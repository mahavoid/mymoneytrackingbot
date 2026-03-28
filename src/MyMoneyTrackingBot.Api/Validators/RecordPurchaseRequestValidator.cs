using FluentValidation;
using MyMoneyTrackingBot.Api.Models.Requests;

namespace MyMoneyTrackingBot.Api.Validators;

public sealed class RecordPurchaseRequestValidator : AbstractValidator<RecordPurchaseRequest>
{
    public RecordPurchaseRequestValidator()
    {
        RuleFor(x => x.TelegramUserId)
            .NotEqual(0)
            .WithMessage("TelegramUserId must be a non-zero value.");

        RuleFor(x => x.TelegramChatId)
            .NotEqual(0)
            .WithMessage("TelegramChatId must be a non-zero value.");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than zero.");

        RuleFor(x => x.Label)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Comment)
            .MaximumLength(500)
            .When(x => x.Comment is not null);

        RuleFor(x => x.Currency)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a 3-letter uppercase ISO code.")
            .When(x => x.Currency is not null);

        RuleFor(x => x.TelegramMessageId)
            .NotEqual(0)
            .WithMessage("TelegramMessageId must be a non-zero value.");
    }
}
