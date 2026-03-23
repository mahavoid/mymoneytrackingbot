using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MyMoneyTrackingBot.Infrastructure.Migrations;
using Testcontainers.PostgreSql;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;

public sealed class PostgreSqlContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("mmtb_test")
        .WithUsername("mmtb")
        .WithPassword("mmtb_test")
        .Build();

    public string ConnectionString => this.container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await this.container.StartAsync();
        await this.ApplyMigrations();
    }

    public async Task DisposeAsync()
    {
        await this.container.DisposeAsync();
    }

    private Task ApplyMigrations()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                [new KeyValuePair<string, string?>("ConnectionStrings:Postgres", this.ConnectionString)])
            .Build();

        var migrator = new DatabaseMigrator(
            configuration: configuration,
            logger: NullLogger<DatabaseMigrator>.Instance);

        return migrator.EnsureUpToDate(applyPendingMigrations: true);
    }
}
