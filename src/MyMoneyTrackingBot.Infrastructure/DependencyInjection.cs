using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Stubs;

namespace MyMoneyTrackingBot.Infrastructure;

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
        services.AddScoped<IUnitOfWork, StubUnitOfWork>();

        return services;
    }
}
