using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;

namespace MyMoneyTrackingBot.Infrastructure.Tests;

public abstract class RepositoryTestBase(PostgreSqlContainerFixture fixture)
    : IClassFixture<PostgreSqlContainerFixture>, IDisposable
{
    private readonly ServiceProvider serviceProvider = BuildServiceProvider(fixture.ConnectionString);

    protected async Task<TestScope> BeginAsync()
    {
        var scope = this.serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await unitOfWork.Begin();
        return new TestScope(
            scope: scope,
            unitOfWork: unitOfWork);
    }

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
