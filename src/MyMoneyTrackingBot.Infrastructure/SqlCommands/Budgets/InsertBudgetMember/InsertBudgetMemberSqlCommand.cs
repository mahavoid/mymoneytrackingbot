using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.InsertBudgetMember;

internal sealed class InsertBudgetMemberSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid BudgetId,
        Guid UserId,
        string Role,
        DateTimeOffset JoinedAt);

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
