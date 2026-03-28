using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache.InsertExchangeRate;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache.SelectExchangeRate;

namespace MyMoneyTrackingBot.Infrastructure.Repositories;

internal sealed class DapperExchangeRateCacheRepository : IExchangeRateCacheRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    private readonly SelectExchangeRateSqlCommand selectExchangeRate;
    private readonly InsertExchangeRateSqlCommand insertExchangeRate;

    public DapperExchangeRateCacheRepository(
        DapperUnitOfWork unitOfWork,
        SelectExchangeRateSqlCommand selectExchangeRate,
        InsertExchangeRateSqlCommand insertExchangeRate)
    {
        this.unitOfWork = unitOfWork;
        this.selectExchangeRate = selectExchangeRate;
        this.insertExchangeRate = insertExchangeRate;
    }

    public async Task<ExchangeRateCacheEntry?> GetRate(
        string baseCurrency,
        string targetCurrency,
        CancellationToken ct = default)
    {
        var row = await this.selectExchangeRate.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectExchangeRateSqlCommand.Parameters(
                BaseCurrency: baseCurrency,
                TargetCurrency: targetCurrency),
            ct: ct);

        return row is not null
            ? new ExchangeRateCacheEntry(
                BaseCurrency: row.BaseCurrency,
                TargetCurrency: row.TargetCurrency,
                Rate: row.Rate,
                FetchedAt: row.FetchedAt)
            : null;
    }

    public async Task Insert(
        ExchangeRateCacheEntry entry,
        CancellationToken ct = default)
    {
        await this.insertExchangeRate.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new InsertExchangeRateSqlCommand.Parameters(
                BaseCurrency: entry.BaseCurrency,
                TargetCurrency: entry.TargetCurrency,
                Rate: entry.Rate,
                FetchedAt: entry.FetchedAt),
            ct: ct);
    }
}
