using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetsByUser;

internal sealed class SelectBudgetsByUserSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid UserId);

    public async Task<IEnumerable<BudgetRow>> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QueryAsync<BudgetRow>(
            command: command);
    }
}
