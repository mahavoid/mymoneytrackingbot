using Dapper;
using MyMoneyTrackingBot.Infrastructure.Data;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.UpdateUserDefaultCurrency;

internal sealed class UpdateUserDefaultCurrencySqlCommand : SqlCommandBase
{
    internal sealed record Parameters(
        long TelegramUserId,
        string DefaultCurrency);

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
