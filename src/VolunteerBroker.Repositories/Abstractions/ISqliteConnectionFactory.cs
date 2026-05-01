using Microsoft.Data.Sqlite;

namespace VolunteerBroker.Repositories.Abstractions;

public interface ISqliteConnectionFactory
{
    SqliteConnection CreateConnection();
}
