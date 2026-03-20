using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectSystemCategories;

internal sealed class SelectSystemCategoriesSqlCommand : SqlCommandBase
{
    public async Task<IEnumerable<CategoryRow>> Execute(
        DapperUnitOfWork unitOfWork,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QueryAsync<CategoryRow>(
            command: command);
    }
}
