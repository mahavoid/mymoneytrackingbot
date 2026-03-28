using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.ExchangeRates;
using MyMoneyTrackingBot.Infrastructure.Migrations;
using MyMoneyTrackingBot.Infrastructure.Repositories;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.ExistsBudgetMember;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectCategoriesByBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectCategoryById;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectSystemCategories;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.InsertBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.InsertBudgetMember;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectActiveBudgetForChat;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetById;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetMembers;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetsByUser;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectPersonalBudgetForUser;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.SelectChatByTelegramChatId;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.SetActiveBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.UpsertChat;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache.SelectExchangeRate;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.ExchangeRateCache.InsertExchangeRate;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.DeletePurchaseById;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.DeletePurchasesByMessageReference;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.InsertPurchase;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.SelectPurchasesByBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.SelectPurchasesByMessageReference;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.SelectUserByTelegramUserId;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.UpdateUserDefaultCurrency;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.UpsertUser;
using MyMoneyTrackingBot.Infrastructure.Services;

namespace MyMoneyTrackingBot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDapperInfrastructure(configuration: configuration);
        services.AddSingleton<DatabaseMigrator>();

        return services;
    }

    public static IServiceCollection AddDapperInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        Dapper.SqlMapper.AddTypeHandler(new DateTimeOffsetTypeHandler());

        services.Configure<DatabaseOptions>(
            configuration.GetSection(key: DatabaseOptions.SectionName));

        services.Configure<ExchangeRateApiOptions>(
            configuration.GetSection(key: ExchangeRateApiOptions.SectionName));

        services.AddSingleton<NpgsqlConnectionFactory>();

        services.AddScoped<DapperUnitOfWork>();
        services.AddScoped<IUnitOfWork>(implementationFactory:
            sp => sp.GetRequiredService<DapperUnitOfWork>());

        // SQL commands (stateless singletons)
        services.AddSingleton<SelectUserByTelegramUserIdSqlCommand>();
        services.AddSingleton<UpsertUserSqlCommand>();
        services.AddSingleton<UpdateUserDefaultCurrencySqlCommand>();
        services.AddSingleton<SelectChatByTelegramChatIdSqlCommand>();
        services.AddSingleton<UpsertChatSqlCommand>();
        services.AddSingleton<SetActiveBudgetSqlCommand>();
        services.AddSingleton<SelectBudgetByIdSqlCommand>();
        services.AddSingleton<SelectActiveBudgetForChatSqlCommand>();
        services.AddSingleton<SelectPersonalBudgetForUserSqlCommand>();
        services.AddSingleton<InsertBudgetSqlCommand>();
        services.AddSingleton<InsertBudgetMemberSqlCommand>();
        services.AddSingleton<SelectBudgetMembersSqlCommand>();
        services.AddSingleton<ExistsBudgetMemberSqlCommand>();
        services.AddSingleton<SelectBudgetsByUserSqlCommand>();
        services.AddSingleton<InsertPurchaseSqlCommand>();
        services.AddSingleton<SelectPurchasesByMessageReferenceSqlCommand>();
        services.AddSingleton<DeletePurchasesByMessageReferenceSqlCommand>();
        services.AddSingleton<SelectPurchasesByBudgetSqlCommand>();
        services.AddSingleton<DeletePurchaseByIdSqlCommand>();
        services.AddSingleton<SelectSystemCategoriesSqlCommand>();
        services.AddSingleton<SelectCategoriesByBudgetSqlCommand>();
        services.AddSingleton<SelectCategoryByIdSqlCommand>();
        services.AddSingleton<SelectExchangeRateSqlCommand>();
        services.AddSingleton<InsertExchangeRateSqlCommand>();

        // Repositories (scoped, depend on DapperUnitOfWork)
        services.AddScoped<IUserRepository, DapperUserRepository>();
        services.AddScoped<IChatRepository, DapperChatRepository>();
        services.AddScoped<IBudgetRepository, DapperBudgetRepository>();
        services.AddScoped<IPurchaseRepository, DapperPurchaseRepository>();
        services.AddScoped<ICategoryRepository, DapperCategoryRepository>();
        services.AddScoped<IExchangeRateCacheRepository, DapperExchangeRateCacheRepository>();

        // Keyword-based categorization service
        services.AddScoped<IPurchaseCategorizationService, KeywordCategorizationService>();

        // Currency converter
        services.AddHttpClient(name: "ExchangeRateApi");
        services.AddScoped<ICurrencyConverter, ExchangeRateApiCurrencyConverter>();

        return services;
    }
}
