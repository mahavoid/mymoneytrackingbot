using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectCategoriesByBudget;

internal sealed class SelectCategoriesByBudgetSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid BudgetId);

    public async Task<IEnumerable<CategoryRow>> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QueryAsync<CategoryRow>(
            command: command);
    }
}
