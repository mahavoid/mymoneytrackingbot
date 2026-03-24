using System.Data;
using Dapper;

namespace MyMoneyTrackingBot.Infrastructure.Data;

/// <summary>
/// Dapper type handler that bridges Npgsql's DateTime (UTC) output for TIMESTAMPTZ columns
/// and the DateTimeOffset fields used in row records.
/// </summary>
internal sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    public override DateTimeOffset Parse(object value)
    {
        return value is DateTime dt
            ? new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc), offset: TimeSpan.Zero)
            : (DateTimeOffset)value;
    }

    public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
    {
        parameter.Value = value.UtcDateTime;
    }
}
