using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache.SelectExchangeRate;

internal sealed class SelectExchangeRateSqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        string BaseCurrency,
        string TargetCurrency);

    public async Task<ExchangeRateCacheRow?> Execute(
        DapperUnitOfWork unitOfWork,
        Parameters parameters,
        CancellationToken ct)
    {
        var command = new CommandDefinition(
            commandText: this.Sql,
            parameters: parameters,
            transaction: unitOfWork.Transaction,
            cancellationToken: ct);

        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<ExchangeRateCacheRow>(
            command: command);
    }
}
