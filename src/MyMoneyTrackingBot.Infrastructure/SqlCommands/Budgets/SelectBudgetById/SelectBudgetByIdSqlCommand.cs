using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetById;

internal sealed class SelectBudgetByIdSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid Id);

    public async Task<BudgetRow?> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<BudgetRow>(
            command: command);
    }
}
