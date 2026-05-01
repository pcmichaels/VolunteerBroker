using Microsoft.Data.Sqlite;
using VolunteerBroker.Repositories.Abstractions;

namespace VolunteerBroker.Repositories.Infrastructure;

public sealed class SqliteSchemaInitializer(ISqliteConnectionFactory connectionFactory)
{
    private readonly ISqliteConnectionFactory _connectionFactory = connectionFactory;

    public async Task EnsureMigratedAsync(string migrationsPath, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(migrationsPath))
        {
            throw new DirectoryNotFoundException($"SQLite migrations path does not exist: {migrationsPath}");
        }

        var migrationFiles = Directory
            .EnumerateFiles(migrationsPath, "*.sql", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        foreach (var migrationFile in migrationFiles)
        {
            var sql = await File.ReadAllTextAsync(migrationFile, cancellationToken);
            if (string.IsNullOrWhiteSpace(sql))
            {
                continue;
            }

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
