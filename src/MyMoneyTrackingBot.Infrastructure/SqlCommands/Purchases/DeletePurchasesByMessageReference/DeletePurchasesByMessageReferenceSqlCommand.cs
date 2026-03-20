using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.DeletePurchasesByMessageReference;

internal sealed class DeletePurchasesByMessageReferenceSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        long TelegramChatId,
        long TelegramMessageId);

    public async Task<int> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.ExecuteAsync(
            command: command);
    }
}
