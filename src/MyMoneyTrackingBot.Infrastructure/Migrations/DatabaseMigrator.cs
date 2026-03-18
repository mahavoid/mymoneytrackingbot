using System.Reflection;
using DbUp;
using DbUp.Engine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MyMoneyTrackingBot.Infrastructure.Migrations;

public sealed class DatabaseMigrator(
    IConfiguration configuration,
    ILogger<DatabaseMigrator> logger)
{
    private readonly IConfiguration configuration = configuration;
    private readonly ILogger<DatabaseMigrator> logger = logger;

    public Task EnsureUpToDate(
        bool applyPendingMigrations,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var connectionString = ResolvePostgresConnectionString(configuration: this.configuration);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "PostgreSQL connection string is not configured. Set ConnectionStrings:Postgres.");

        EnsureDatabase.For.PostgresqlDatabase(connectionString: connectionString);

        var upgrader = CreateUpgrader(connectionString: connectionString);
        var pendingScripts = upgrader
            .GetScriptsToExecute()
            .Select(selector: script => script.Name)
            .ToArray();

        if (pendingScripts.Length == 0)
        {
            this.logger.LogInformation(
                "Database is up to date. No pending migrations found.");
            return Task.CompletedTask;
        }

        if (!applyPendingMigrations)
        {
            throw new InvalidOperationException(
                $"Database has {pendingScripts.Length} pending migration(s), but startup auto-migration is disabled. Pending scripts: {string.Join(separator: ", ", values: pendingScripts)}");
        }

        this.logger.LogInformation(
            "Applying {Count} pending migration(s): {Scripts}",
            pendingScripts.Length,
            string.Join(separator: ", ", values: pendingScripts));

        var upgradeResult = upgrader.PerformUpgrade();
        if (!upgradeResult.Successful)
            throw upgradeResult.Error ?? new InvalidOperationException("Database migration failed.");

        var verificationUpgrader = CreateUpgrader(connectionString: connectionString);
        var remainingScripts = verificationUpgrader
            .GetScriptsToExecute()
            .Select(selector: script => script.Name)
            .ToArray();

        if (remainingScripts.Length > 0)
        {
            throw new InvalidOperationException(
                $"Database migration did not fully complete. Remaining pending scripts: {string.Join(separator: ", ", values: remainingScripts)}");
        }

        this.logger.LogInformation("Database migrations completed successfully.");

        return Task.CompletedTask;
    }

    private static string ResolvePostgresConnectionString(IConfiguration configuration)
    {
        var fromConnectionStrings = configuration.GetConnectionString(name: "Postgres");
        if (!string.IsNullOrWhiteSpace(fromConnectionStrings))
            return fromConnectionStrings;

        var fromDatabaseSection = configuration["Database:ConnectionString"];
        return fromDatabaseSection ?? string.Empty;
    }

    private static UpgradeEngine CreateUpgrader(string connectionString)
    {
        var assembly = Assembly.GetExecutingAssembly();
        return DeployChanges.To
            .PostgresqlDatabase(connectionString: connectionString)
            .WithScriptsEmbeddedInAssembly(
                assembly: assembly,
                filter: scriptName =>
                    scriptName.Contains(value: ".Migrations.", comparisonType: StringComparison.Ordinal) &&
                    scriptName.EndsWith(value: ".sql", comparisonType: StringComparison.OrdinalIgnoreCase))
            .LogToConsole()
            .Build();
    }
}