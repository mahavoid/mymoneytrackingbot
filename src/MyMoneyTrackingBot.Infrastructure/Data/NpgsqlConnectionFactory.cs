using Microsoft.Extensions.Options;
using Npgsql;

namespace MyMoneyTrackingBot.Infrastructure.Data;

internal sealed class NpgsqlConnectionFactory
{
    private readonly NpgsqlDataSource dataSource;

    public NpgsqlConnectionFactory(IOptions<DatabaseOptions> options)
    {
        this.dataSource = new NpgsqlDataSourceBuilder(connectionString: options.Value.Postgres).Build();
    }

    public NpgsqlConnection Create()
    {
        return this.dataSource.CreateConnection();
    }
}
