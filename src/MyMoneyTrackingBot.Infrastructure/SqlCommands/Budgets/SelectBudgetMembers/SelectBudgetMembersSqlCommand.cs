using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetMembers;

internal sealed class SelectBudgetMembersSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid BudgetId);

    public async Task<IEnumerable<BudgetMemberRow>> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QueryAsync<BudgetMemberRow>(
            command: command);
    }
}
