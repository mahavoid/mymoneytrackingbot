using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.SetActiveBudget;

internal sealed class SetActiveBudgetSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid ChatId,
        Guid BudgetId);

    public async Task Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        await unitOfWork.Connection.ExecuteAsync(
            command: command);
    }
}
