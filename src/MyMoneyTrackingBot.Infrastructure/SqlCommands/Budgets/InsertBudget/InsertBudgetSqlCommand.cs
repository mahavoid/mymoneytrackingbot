using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.InsertBudget;

internal sealed class InsertBudgetSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid Id,
        string Name,
        Guid OwnerId,
        string Currency,
        DateTimeOffset CreatedAt,
        bool IsPersonal);

    public async Task<BudgetRow> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleAsync<BudgetRow>(
            command: command);
    }
}
