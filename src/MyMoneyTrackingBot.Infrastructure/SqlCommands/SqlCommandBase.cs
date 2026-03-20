using System.Reflection;

namespace MyMoneyTrackingBot.Infrastructure.SqlCommands;

internal abstract class SqlCommandBase
{
    private readonly Lazy<string> sql;

    protected SqlCommandBase()
    {
        this.sql = new Lazy<string>(valueFactory: this.LoadSql);
    }

    protected string Sql => this.sql.Value;

    protected virtual string GetSqlFileName()
    {
        var typeName = this.GetType().Name;
        var suffix = "SqlCommand";
        var baseName = typeName.EndsWith(
            value: suffix,
            comparisonType: StringComparison.Ordinal)
            ? typeName[..^suffix.Length]
            : typeName;

        return baseName + ".sql";
    }

    private string LoadSql()
    {
        var assembly = this.GetType().Assembly;
        var resourceNamespace = this.GetType().Namespace!;
        var resourceName = resourceNamespace + "." + this.GetSqlFileName();

        using var stream = assembly.GetManifestResourceStream(name: resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException(
                $"Embedded SQL resource '{resourceName}' not found. " +
                $"Ensure the .sql file is marked as EmbeddedResource and follows the naming convention.");
        }

        using var reader = new StreamReader(stream: stream);
        return reader.ReadToEnd();
    }
}
