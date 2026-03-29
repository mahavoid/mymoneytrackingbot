namespace MyMoneyTrackingBot.Bot.Sessions;

public enum CreateBudgetStep
{
    AwaitingName,
    AwaitingCurrency,
    AwaitingType
}

public sealed record CreateBudgetSession(
    CreateBudgetStep Step,
    string? Name,
    string? Currency,
    bool? IsPersonal);
