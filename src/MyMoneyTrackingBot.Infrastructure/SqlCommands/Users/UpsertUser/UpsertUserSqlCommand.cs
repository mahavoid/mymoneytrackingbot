using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.UpsertUser;

internal sealed class UpsertUserSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid Id,
        long TelegramUserId,
        string? TelegramUsername,
        long? PersonalChatId,
        DateTimeOffset CreatedAt);

    public async Task<UserRow> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleAsync<UserRow>(
            command: command);
    }
}
