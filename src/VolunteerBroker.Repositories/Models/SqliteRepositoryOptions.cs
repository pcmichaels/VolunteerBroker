namespace VolunteerBroker.Repositories.Models;

public sealed class SqliteRepositoryOptions
{
    public const string SectionName = "Sqlite";

    public string ConnectionString { get; init; } = "Data Source=data/volunteer-broker.db";

    public string MigrationsPath { get; init; } = "data/sqlite/migrations";
}
