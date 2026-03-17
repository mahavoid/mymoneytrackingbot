namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IUnitOfWork : IAsyncDisposable
{
    Task Begin(CancellationToken ct = default);
    Task Commit(CancellationToken ct = default);
    Task Rollback(CancellationToken ct = default);
}
