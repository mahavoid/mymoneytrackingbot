using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.ExistsBudgetMember;

internal sealed class ExistsBudgetMemberSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid BudgetId,
        Guid UserId);

    public async Task<bool> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.ExecuteScalarAsync<bool>(
            command: command);
    }
}
