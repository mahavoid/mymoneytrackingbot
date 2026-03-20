using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.SelectChatByTelegramChatId;

internal sealed class SelectChatByTelegramChatIdSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        long TelegramChatId);

    public async Task<ChatRow?> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<ChatRow>(
            command: command);
    }
}
