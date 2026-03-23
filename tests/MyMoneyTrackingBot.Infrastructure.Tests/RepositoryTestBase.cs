using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;

namespace MyMoneyTrackingBot.Infrastructure.Tests;

public abstract class RepositoryTestBase(PostgreSqlContainerFixture fixture)
    : IClassFixture<PostgreSqlContainerFixture>, IDisposable
{
    private readonly ServiceProvider serviceProvider = BuildServiceProvider(fixture.ConnectionString);

    protected IServiceScope CreateScope() => this.serviceProvider.CreateScope();

    public void Dispose() => this.serviceProvider.Dispose();

    private static ServiceProvider BuildServiceProvider(string connectionString)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                [new KeyValuePair<string, string?>("ConnectionStrings:Postgres", connectionString)])
            .Build();

        var services = new ServiceCollection();
        services.AddDapperInfrastructure(configuration: configuration);
        return services.BuildServiceProvider();
    }
}
