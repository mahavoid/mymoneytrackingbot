namespace MyMoneyTrackingBot.Infrastructure.Data;

public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    public string Postgres { get; set; } = string.Empty;
}
