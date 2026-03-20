using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.SelectPurchasesByMessageReference;

internal sealed class SelectPurchasesByMessageReferenceSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        long TelegramChatId,
        long TelegramMessageId);

    public async Task<IEnumerable<PurchaseRow>> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QueryAsync<PurchaseRow>(
            command: command);
    }
}
