using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.InsertPurchase;

internal sealed class InsertPurchaseSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        Guid Id,
        Guid BudgetId,
        Guid UserId,
        Guid ChatId,
        Guid CategoryId,
        decimal Amount,
        string Label,
        string? Comment,
        decimal? OriginalAmount,
        string? OriginalCurrency,
        long TelegramMessageId,
        DateTimeOffset CreatedAt);

    public async Task<PurchaseRow> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleAsync<PurchaseRow>(
            command: command);
    }
}
