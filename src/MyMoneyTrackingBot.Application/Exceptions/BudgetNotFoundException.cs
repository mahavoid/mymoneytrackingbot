namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class BudgetNotFoundException : Exception
{
    public Guid BudgetId { get; }

    public BudgetNotFoundException(Guid budgetId)
        : base($"Budget {budgetId} was not found.")
    {
        BudgetId = budgetId;
    }
}
