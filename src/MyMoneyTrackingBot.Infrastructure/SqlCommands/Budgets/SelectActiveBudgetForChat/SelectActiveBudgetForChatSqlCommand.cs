using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectActiveBudgetForChat;

internal sealed class SelectActiveBudgetForChatSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid ChatId);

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
