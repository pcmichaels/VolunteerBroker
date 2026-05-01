using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class VolunteerRepository(ISqliteConnectionFactory connectionFactory) : IVolunteerRepository
{
    public async Task<Volunteer> CreateAsync(Volunteer volunteer, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Volunteers (Id, DisplayName, Email, Phone, HomeLocation, CreatedUtc) VALUES (@Id, @DisplayName, @Email, @Phone, @HomeLocation, @CreatedUtc);";
        cmd.Parameters.AddWithValue("@Id", volunteer.Id.ToString());
        cmd.Parameters.AddWithValue("@DisplayName", volunteer.DisplayName);
        cmd.Parameters.AddWithValue("@Email", volunteer.Email);
        cmd.Parameters.AddWithValue("@Phone", volunteer.Phone);
        cmd.Parameters.AddWithValue("@HomeLocation", volunteer.HomeLocation);
        cmd.Parameters.AddWithValue("@CreatedUtc", SqliteValueConverters.ToSqliteDateTime(volunteer.CreatedUtc));
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return volunteer;
    }

    public async Task<Volunteer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, DisplayName, Email, Phone, HomeLocation, CreatedUtc FROM Volunteers WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<Volunteer>> ListAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<Volunteer>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, DisplayName, Email, Phone, HomeLocation, CreatedUtc FROM Volunteers ORDER BY DisplayName ASC;";
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<bool> UpdateAsync(Volunteer volunteer, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Volunteers SET DisplayName = @DisplayName, Email = @Email, Phone = @Phone, HomeLocation = @HomeLocation WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", volunteer.Id.ToString());
        cmd.Parameters.AddWithValue("@DisplayName", volunteer.DisplayName);
        cmd.Parameters.AddWithValue("@Email", volunteer.Email);
        cmd.Parameters.AddWithValue("@Phone", volunteer.Phone);
        cmd.Parameters.AddWithValue("@HomeLocation", volunteer.HomeLocation);
        return await cmd.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static Volunteer Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        DisplayName = reader.ReadString("DisplayName"),
        Email = reader.ReadString("Email"),
        Phone = reader.ReadString("Phone"),
        HomeLocation = reader.ReadString("HomeLocation"),
        CreatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("CreatedUtc")),
    };
}
