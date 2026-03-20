using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.SelectUserByTelegramUserId;

internal sealed class SelectUserByTelegramUserIdSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        long TelegramUserId);

    public async Task<UserRow?> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<UserRow>(
            command: command);
    }
}
