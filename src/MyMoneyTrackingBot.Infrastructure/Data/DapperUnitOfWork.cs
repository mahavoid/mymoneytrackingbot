using MyMoneyTrackingBot.Application.Abstractions;
using Npgsql;

namespace MyMoneyTrackingBot.Infrastructure.Data;

internal sealed class DapperUnitOfWork : IUnitOfWork, IAsyncDisposable
{
    private readonly NpgsqlConnectionFactory factory;
    private NpgsqlConnection? connection;
    private NpgsqlTransaction? transaction;

    public DapperUnitOfWork(NpgsqlConnectionFactory factory)
    {
        this.factory = factory;
    }

    public NpgsqlConnection Connection =>
        this.connection ?? throw new InvalidOperationException(
            "Connection is not available. Call Begin() before accessing the connection.");

    public NpgsqlTransaction? Transaction => this.transaction;

    public async Task Begin(CancellationToken ct = default)
    {
        this.connection = this.factory.Create();
        await this.connection.OpenAsync(cancellationToken: ct);
        this.transaction = await this.connection.BeginTransactionAsync(cancellationToken: ct);
    }

    public async Task Commit(CancellationToken ct = default)
    {
        if (this.transaction is not null)
        {
            await this.transaction.CommitAsync(cancellationToken: ct);
            await this.transaction.DisposeAsync();
            this.transaction = null;
        }
    }

    public async Task Rollback(CancellationToken ct = default)
    {
        if (this.transaction is not null)
        {
            await this.transaction.RollbackAsync(cancellationToken: ct);
            await this.transaction.DisposeAsync();
            this.transaction = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (this.transaction is not null)
        {
            await this.transaction.DisposeAsync();
            this.transaction = null;
        }

        if (this.connection is not null)
        {
            await this.connection.DisposeAsync();
            this.connection = null;
        }
    }
}
