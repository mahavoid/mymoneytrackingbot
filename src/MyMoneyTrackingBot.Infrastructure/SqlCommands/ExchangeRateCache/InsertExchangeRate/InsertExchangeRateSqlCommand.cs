using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache.InsertExchangeRate;

internal sealed class InsertExchangeRateSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        string BaseCurrency,
        string TargetCurrency,
        decimal Rate,
        DateTimeOffset FetchedAt);

    public async Task Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        await unitOfWork.Connection.ExecuteAsync(command: command);
    }
}
