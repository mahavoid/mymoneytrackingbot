using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.Services;

namespace MyMoneyTrackingBot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<IBudgetService, BudgetService>();

        return services;
    }
}
