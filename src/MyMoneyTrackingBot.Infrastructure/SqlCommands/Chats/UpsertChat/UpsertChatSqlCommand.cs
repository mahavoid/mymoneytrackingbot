using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.UpsertChat;

internal sealed class UpsertChatSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid Id,
        long TelegramChatId,
        bool IsGroup,
        string? Title,
        Guid? ActiveBudgetId);

    public async Task<ChatRow> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleAsync<ChatRow>(
            command: command);
    }
}
