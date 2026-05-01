using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class OrganisationRepository(ISqliteConnectionFactory connectionFactory) : IOrganisationRepository
{
    public async Task<Organisation> CreateAsync(Organisation organisation, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Organisations (Id, Name, ContactEmail, ContactPhone, ServiceArea, CreatedUtc) VALUES (@Id, @Name, @ContactEmail, @ContactPhone, @ServiceArea, @CreatedUtc);";
        cmd.Parameters.AddWithValue("@Id", organisation.Id.ToString());
        cmd.Parameters.AddWithValue("@Name", organisation.Name);
        cmd.Parameters.AddWithValue("@ContactEmail", organisation.ContactEmail);
        cmd.Parameters.AddWithValue("@ContactPhone", organisation.ContactPhone);
        cmd.Parameters.AddWithValue("@ServiceArea", organisation.ServiceArea);
        cmd.Parameters.AddWithValue("@CreatedUtc", SqliteValueConverters.ToSqliteDateTime(organisation.CreatedUtc));
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return organisation;
    }

    public async Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, ContactEmail, ContactPhone, ServiceArea, CreatedUtc FROM Organisations WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<Organisation>> ListAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<Organisation>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, ContactEmail, ContactPhone, ServiceArea, CreatedUtc FROM Organisations ORDER BY Name ASC;";
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<bool> UpdateAsync(Organisation organisation, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Organisations SET Name = @Name, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone, ServiceArea = @ServiceArea WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", organisation.Id.ToString());
        cmd.Parameters.AddWithValue("@Name", organisation.Name);
        cmd.Parameters.AddWithValue("@ContactEmail", organisation.ContactEmail);
        cmd.Parameters.AddWithValue("@ContactPhone", organisation.ContactPhone);
        cmd.Parameters.AddWithValue("@ServiceArea", organisation.ServiceArea);
        return await cmd.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static Organisation Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        Name = reader.ReadString("Name"),
        ContactEmail = reader.ReadString("ContactEmail"),
        ContactPhone = reader.ReadString("ContactPhone"),
        ServiceArea = reader.ReadString("ServiceArea"),
        CreatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("CreatedUtc")),
    };
}
