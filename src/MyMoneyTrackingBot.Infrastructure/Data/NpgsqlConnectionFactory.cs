using Microsoft.Extensions.Options;
using Npgsql;

namespace MyMoneyTrackingBot.Infrastructure.Data;

internal sealed class NpgsqlConnectionFactory
{
    private readonly string connectionString;

    public NpgsqlConnectionFactory(IOptions<DatabaseOptions> options)
    {
        this.connectionString = options.Value.Postgres;
    }

    public NpgsqlConnection Create()
    {
        return new NpgsqlConnection(connectionString: this.connectionString);
    }
}
