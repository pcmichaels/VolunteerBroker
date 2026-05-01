using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class SkillOfferRepository(ISqliteConnectionFactory connectionFactory) : ISkillOfferRepository
{
    public async Task<SkillOffer> CreateAsync(SkillOffer offer, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO SkillOffers (Id, VolunteerId, ServiceType, HoursAvailablePerWeek, Notes, IsActive, CreatedUtc, UpdatedUtc) VALUES (@Id, @VolunteerId, @ServiceType, @HoursAvailablePerWeek, @Notes, @IsActive, @CreatedUtc, @UpdatedUtc);";
        cmd.Parameters.AddWithValue("@Id", offer.Id.ToString());
        cmd.Parameters.AddWithValue("@VolunteerId", offer.VolunteerId.ToString());
        cmd.Parameters.AddWithValue("@ServiceType", offer.ServiceType);
        cmd.Parameters.AddWithValue("@HoursAvailablePerWeek", offer.HoursAvailablePerWeek);
        cmd.Parameters.AddWithValue("@Notes", offer.Notes);
        cmd.Parameters.AddWithValue("@IsActive", offer.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@CreatedUtc", SqliteValueConverters.ToSqliteDateTime(offer.CreatedUtc));
        cmd.Parameters.AddWithValue("@UpdatedUtc", SqliteValueConverters.ToSqliteDateTime(offer.UpdatedUtc));
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return offer;
    }

    public async Task<SkillOffer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, VolunteerId, ServiceType, HoursAvailablePerWeek, Notes, IsActive, CreatedUtc, UpdatedUtc FROM SkillOffers WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<SkillOffer>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        var results = new List<SkillOffer>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, VolunteerId, ServiceType, HoursAvailablePerWeek, Notes, IsActive, CreatedUtc, UpdatedUtc FROM SkillOffers WHERE VolunteerId = @VolunteerId ORDER BY UpdatedUtc DESC;";
        cmd.Parameters.AddWithValue("@VolunteerId", volunteerId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<bool> UpdateAsync(SkillOffer offer, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE SkillOffers SET ServiceType = @ServiceType, HoursAvailablePerWeek = @HoursAvailablePerWeek, Notes = @Notes, IsActive = @IsActive, UpdatedUtc = @UpdatedUtc WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", offer.Id.ToString());
        cmd.Parameters.AddWithValue("@ServiceType", offer.ServiceType);
        cmd.Parameters.AddWithValue("@HoursAvailablePerWeek", offer.HoursAvailablePerWeek);
        cmd.Parameters.AddWithValue("@Notes", offer.Notes);
        cmd.Parameters.AddWithValue("@IsActive", offer.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@UpdatedUtc", SqliteValueConverters.ToSqliteDateTime(offer.UpdatedUtc));
        return await cmd.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static SkillOffer Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        VolunteerId = reader.ReadGuid("VolunteerId"),
        ServiceType = reader.ReadString("ServiceType"),
        HoursAvailablePerWeek = reader.ReadDecimal("HoursAvailablePerWeek"),
        Notes = reader.ReadString("Notes"),
        IsActive = reader.ReadBool("IsActive"),
        CreatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("CreatedUtc")),
        UpdatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("UpdatedUtc")),
    };
}
