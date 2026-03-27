namespace MyMoneyTrackingBot.Application.Exceptions;

public sealed class BudgetTypeMismatchException : Exception
{
    public BudgetTypeMismatchException(string message) : base(message) { }
}
