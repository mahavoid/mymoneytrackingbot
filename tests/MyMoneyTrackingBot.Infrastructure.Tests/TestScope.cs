using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Application.Abstractions;

namespace MyMoneyTrackingBot.Infrastructure.Tests;

public sealed class TestScope : IAsyncDisposable
{
    private readonly IServiceScope scope;

    internal TestScope(
        IServiceScope scope,
        IUnitOfWork unitOfWork)
    {
        this.scope = scope;
        this.UnitOfWork = unitOfWork;
    }

    public IUnitOfWork UnitOfWork { get; }

    public T Resolve<T>() where T : notnull =>
        this.scope.ServiceProvider.GetRequiredService<T>();

    public async ValueTask DisposeAsync()
    {
        if (this.scope is IAsyncDisposable asyncScope)
            await asyncScope.DisposeAsync();
        else
            this.scope.Dispose();
    }
}
