using Microsoft.Extensions.Options;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Infrastructure;
using VolunteerBroker.Repositories.Models;

namespace VolunteerBroker.Repositories.Tests.Infrastructure;

internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly string _dbPath;

    public ISqliteConnectionFactory ConnectionFactory { get; }

    public SqliteTestDatabase()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"volunteer-broker-tests-{Guid.NewGuid():N}.db");
        var options = Options.Create(new SqliteRepositoryOptions
        {
            ConnectionString = $"Data Source={_dbPath}",
        });

        ConnectionFactory = new SqliteConnectionFactory(options);
    }

    public async Task InitializeAsync()
    {
        var migrationPath = ResolveMigrationsPath();
        var initializer = new SqliteSchemaInitializer(ConnectionFactory);
        await initializer.EnsureMigratedAsync(migrationPath);
    }

    private static string ResolveMigrationsPath()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "data", "sqlite", "migrations");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not resolve data/sqlite/migrations for repository tests.");
    }

    public ValueTask DisposeAsync()
    {
        if (File.Exists(_dbPath))
        {
            try
            {
                File.Delete(_dbPath);
            }
            catch (IOException)
            {
            }
        }

        return ValueTask.CompletedTask;
    }
}
