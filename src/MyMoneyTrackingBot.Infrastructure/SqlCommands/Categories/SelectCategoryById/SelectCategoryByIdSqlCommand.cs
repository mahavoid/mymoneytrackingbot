using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectCategoryById;

internal sealed class SelectCategoryByIdSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid Id);

    public async Task<CategoryRow?> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<CategoryRow>(
            command: command);
    }
}
