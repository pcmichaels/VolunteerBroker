using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Models;

namespace VolunteerBroker.Repositories.Infrastructure;

public sealed class SqliteConnectionFactory(IOptions<SqliteRepositoryOptions> options) : ISqliteConnectionFactory
{
    private readonly string _connectionString = options.Value.ConnectionString;

    public SqliteConnection CreateConnection()
    {
        return new SqliteConnection(_connectionString);
    }
}
