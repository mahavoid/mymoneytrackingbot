using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Infrastructure.Stubs;

public static class DependencyInjection
{
    public static IServiceCollection AddStubInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<StubDataStore>();
        services.AddSingleton<IUserRepository, StubUserRepository>();
        services.AddSingleton<IChatRepository, StubChatRepository>();
        services.AddSingleton<IBudgetRepository, StubBudgetRepository>();
        services.AddSingleton<IPurchaseRepository, StubPurchaseRepository>();
        services.AddSingleton<ICategoryRepository, StubCategoryRepository>();
        services.AddSingleton<IPurchaseCategorizationService, StubPurchaseCategorizationService>();
        services.AddSingleton<StubCurrencyConverter>();
        services.AddSingleton<ICurrencyConverter>(sp => sp.GetRequiredService<StubCurrencyConverter>());
        services.AddSingleton<StubExchangeRateCacheRepository>();
        services.AddSingleton<IExchangeRateCacheRepository>(sp => sp.GetRequiredService<StubExchangeRateCacheRepository>());
        services.AddScoped<IUnitOfWork, StubUnitOfWork>();

        return services;
    }
}
