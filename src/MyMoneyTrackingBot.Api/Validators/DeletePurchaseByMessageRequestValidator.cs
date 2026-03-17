using FluentValidation;
using MyMoneyTrackingBot.Api.Models.Requests;

namespace MyMoneyTrackingBot.Api.Validators;

public sealed class DeletePurchaseByMessageRequestValidator : AbstractValidator<DeletePurchaseByMessageRequest>
{
    public DeletePurchaseByMessageRequestValidator()
    {
        RuleFor(x => x.TelegramChatId)
            .NotEqual(0)
            .WithMessage("TelegramChatId must be a non-zero value.");

        RuleFor(x => x.ReferencedMessageId)
            .NotEqual(0)
            .WithMessage("ReferencedMessageId must be a non-zero value.");

        RuleFor(x => x.RequestingTelegramUserId)
            .NotEqual(0)
            .WithMessage("RequestingTelegramUserId must be a non-zero value.");
    }
}
