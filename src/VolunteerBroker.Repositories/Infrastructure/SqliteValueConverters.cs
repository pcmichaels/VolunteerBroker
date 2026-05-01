using Microsoft.Data.Sqlite;

namespace VolunteerBroker.Repositories.Infrastructure;

internal static class SqliteValueConverters
{
    public static string ToSqliteDateTime(DateTime value) => value.ToUniversalTime().ToString("O");

    public static DateTime FromSqliteDateTime(string value) => DateTime.Parse(value, null, System.Globalization.DateTimeStyles.RoundtripKind);

    public static Guid ReadGuid(this SqliteDataReader reader, string column)
        => Guid.Parse(reader.GetString(reader.GetOrdinal(column)));

    public static Guid? ReadNullableGuid(this SqliteDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal))
        {
            return null;
        }

        return Guid.Parse(reader.GetString(ordinal));
    }

    public static string ReadString(this SqliteDataReader reader, string column)
        => reader.GetString(reader.GetOrdinal(column));

    public static decimal ReadDecimal(this SqliteDataReader reader, string column)
        => reader.GetDecimal(reader.GetOrdinal(column));

    public static bool ReadBool(this SqliteDataReader reader, string column)
        => reader.GetInt32(reader.GetOrdinal(column)) == 1;
}
